import { Component, DestroyRef, OnInit, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormBuilder, FormControl } from '@angular/forms';
import { debounceTime, distinctUntilChanged } from 'rxjs';
import { BulkImportResult, ClientDto } from '../../../core/models/api.models';
import { IspApiService } from '../../../core/services/isp-api.service';
import { NotificationService } from '../../../core/services/notification.service';
import { ISP_VALIDATORS, triggerBlobDownload } from '../../../shared/utils/validation.utils';

@Component({
  selector: 'app-clients',
  templateUrl: './clients.component.html'
})
export class ClientsComponent implements OnInit {
  private readonly destroyRef = inject(DestroyRef);
  private readonly fb = inject(FormBuilder);

  clients: ClientDto[] = [];
  totalCount = 0;
  page = 1;
  readonly pageSize = 10;

  readonly searchControl = new FormControl('', { nonNullable: true });
  statusFilter = '';

  clientModalOpen = false;
  editingClient: ClientDto | null = null;

  bulkModalOpen = false;
  selectedFile: File | null = null;
  bulkResult: BulkImportResult | null = null;

  readonly clientForm = this.fb.nonNullable.group({
    name: ['', ISP_VALIDATORS.personName],
    lastname: ['', ISP_VALIDATORS.personName],
    identification: ['', ISP_VALIDATORS.identification],
    email: ['', ISP_VALIDATORS.email],
    phoneNumber: ['', ISP_VALIDATORS.phone],
    address: ['', ISP_VALIDATORS.address],
    referenceAddress: ['', ISP_VALIDATORS.address]
  });

  constructor(
    private readonly api: IspApiService,
    private readonly notify: NotificationService
  ) {}

  ngOnInit(): void {
    this.searchControl.valueChanges
      .pipe(debounceTime(300), distinctUntilChanged(), takeUntilDestroyed(this.destroyRef))
      .subscribe(() => {
        this.page = 1;
        this.loadClients();
      });

    this.loadClients();
  }

  loadClients(): void {
    const isActive =
      this.statusFilter === 'true' ? true : this.statusFilter === 'false' ? false : undefined;

    this.api
      .getClients({
        page: this.page,
        pageSize: this.pageSize,
        search: this.searchControl.value.trim() || undefined,
        isActive
      })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((res) => {
        this.clients = res.items;
        this.totalCount = res.totalCount;
      });
  }

  openCreate(): void {
    this.editingClient = null;
    this.clientForm.reset();
    this.clientModalOpen = true;
  }

  openEdit(client: ClientDto): void {
    this.editingClient = client;
    this.clientForm.reset({
      name: client.name,
      lastname: client.lastname,
      identification: client.identification,
      email: client.email,
      phoneNumber: client.phoneNumber,
      address: client.address,
      referenceAddress: client.referenceAddress
    });
    this.clientModalOpen = true;
  }

  submitClient(): void {
    if (this.clientForm.invalid) {
      this.clientForm.markAllAsTouched();
      return;
    }

    const payload = this.clientForm.getRawValue();
    const obs = this.editingClient
      ? this.api.updateClient(this.editingClient.clientId, payload)
      : this.api.createClient(payload);

    obs.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => {
      this.clientModalOpen = false;
      this.loadClients();
    });
  }

  toggleStatus(client: ClientDto): void {
    this.api
      .changeClientStatus(client.clientId, !client.isActive)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(() => this.loadClients());
  }

  remove(client: ClientDto): void {
    if (!window.confirm(`¿Desea eliminar lógicamente al cliente ${client.name} ${client.lastname}?`)) {
      return;
    }
    this.api
      .deleteClient(client.clientId)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(() => this.loadClients());
  }

  openBulkModal(): void {
    this.selectedFile = null;
    this.bulkResult = null;
    this.bulkModalOpen = true;
  }

  onFileSelected(event: Event): void {
    const input = event.target as HTMLInputElement;
    this.selectedFile = input.files?.[0] ?? null;
  }

  downloadTemplate(): void {
    this.api
      .downloadClientsTemplate()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((blob) => triggerBlobDownload(blob, 'plantilla_clientes.xlsx'));
  }

  uploadBulk(): void {
    if (!this.selectedFile) {
      this.notify.warning('Seleccione un archivo .xlsx o .csv antes de importar.');
      return;
    }

    this.api
      .bulkImportClients(this.selectedFile)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((res) => {
        this.bulkResult = res;
        this.loadClients();
      });
  }
}
