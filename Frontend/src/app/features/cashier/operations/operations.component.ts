import { Component, DestroyRef, OnInit, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormBuilder, FormControl, Validators } from '@angular/forms';
import { debounceTime, distinctUntilChanged, filter, forkJoin } from 'rxjs';
import {
  ClientDto,
  ContractDto,
  MyCashDto,
  PaymentDto,
  PaymentMethodDto,
  ServiceDto,
  TurnDto
} from '../../../core/models/api.models';
import { IspApiService } from '../../../core/services/isp-api.service';
import { NotificationService } from '../../../core/services/notification.service';
import { ISP_VALIDATORS } from '../../../shared/utils/validation.utils';

@Component({
  selector: 'app-operations',
  templateUrl: './operations.component.html'
})
export class OperationsComponent implements OnInit {
  private readonly destroyRef = inject(DestroyRef);
  private readonly fb = inject(FormBuilder);

  myCashes: MyCashDto[] = [];
  queue: TurnDto[] = [];
  services: ServiceDto[] = [];
  paymentMethods: PaymentMethodDto[] = [];

  readonly identificationSearch = new FormControl('', { nonNullable: true });
  currentClient: ClientDto | null = null;
  clientContracts: ContractDto[] = [];
  clientPayments: PaymentDto[] = [];

  turnNotes = '';

  hireModalOpen = false;
  paymentModalOpen = false;
  changeServiceModalOpen = false;
  changeMethodModalOpen = false;
  selectedContract: ContractDto | null = null;

  readonly hireForm = this.fb.nonNullable.group({
    name: ['', ISP_VALIDATORS.personName],
    lastname: ['', ISP_VALIDATORS.personName],
    identification: ['', ISP_VALIDATORS.identification],
    email: ['', ISP_VALIDATORS.email],
    phoneNumber: ['', ISP_VALIDATORS.phone],
    address: ['', ISP_VALIDATORS.address],
    referenceAddress: ['', ISP_VALIDATORS.address],
    serviceId: [0, [Validators.required, Validators.min(1)]],
    methodPaymentId: [0, [Validators.required, Validators.min(1)]]
  });

  readonly paymentForm = this.fb.nonNullable.group({
    amount: [0, [Validators.required, Validators.min(0.01), Validators.max(99999.99)]]
  });

  readonly changeServiceForm = this.fb.nonNullable.group({
    serviceId: [0, [Validators.required, Validators.min(1)]]
  });

  readonly changeMethodForm = this.fb.nonNullable.group({
    methodPaymentId: [0, [Validators.required, Validators.min(1)]]
  });

  constructor(
    private readonly api: IspApiService,
    private readonly notify: NotificationService
  ) {}

  get openCash(): MyCashDto | null {
    return this.myCashes.find((c) => c.isOpenByMe) ?? null;
  }

  get activeTurn(): TurnDto | null {
    return this.queue.find((t) => t.statusId === 'EAT') ?? null;
  }

  ngOnInit(): void {
    forkJoin({
      cashes: this.api.getMyCashes(),
      services: this.api.getServices(),
      methods: this.api.getPaymentMethods()
    })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(({ cashes, services, methods }) => {
        this.myCashes = cashes;
        this.services = services;
        this.paymentMethods = methods;
        if (this.openCash) {
          this.loadQueue();
        }
      });

    this.identificationSearch.valueChanges
      .pipe(
        debounceTime(300),
        distinctUntilChanged(),
        filter((val) => /^\d{10,13}$/.test(val.trim())),
        takeUntilDestroyed(this.destroyRef)
      )
      .subscribe((val) => this.lookupClient(val.trim(), true));
  }

  refreshCashes(): void {
    this.api
      .getMyCashes()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((cashes) => {
        this.myCashes = cashes;
        if (this.openCash) {
          this.loadQueue();
        } else {
          this.queue = [];
        }
      });
  }

  openCashAction(cash: MyCashDto): void {
    this.api
      .openCash(cash.cashId)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => this.refreshCashes(),
        error: () => this.refreshCashes()
      });
  }

  closeCashAction(cash: MyCashDto): void {
    this.api
      .closeCash(cash.cashId)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(() => this.refreshCashes());
  }

  loadQueue(): void {
    if (!this.openCash) return;
    this.api
      .getTurnQueue()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((q) => {
        this.queue = q;
      });
  }

  startTurn(turn: TurnDto): void {
    this.api
      .startTurn(turn.turnId)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(() => {
        this.turnNotes = '';
        this.loadQueue();
      });
  }

  completeTurn(turn: TurnDto): void {
    this.api
      .completeTurn(turn.turnId, this.currentClient?.clientId ?? null, this.turnNotes)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(() => {
        this.turnNotes = '';
        this.loadQueue();
      });
  }

  cancelTurn(turn: TurnDto): void {
    this.api
      .cancelTurn(turn.turnId)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(() => this.loadQueue());
  }

  manualSearch(): void {
    const id = this.identificationSearch.value.trim();
    if (!/^\d{10,13}$/.test(id)) {
      this.notify.warning('Ingrese una identificación numérica válida de 10 a 13 dígitos.');
      return;
    }
    this.lookupClient(id, false);
  }

  private lookupClient(identification: string, silentNotFound: boolean): void {
    this.api
      .findClientByIdentification(identification, silentNotFound)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (client) => {
          this.currentClient = client;
          this.loadClientPortfolio(client.clientId);
        },
        error: () => {
          this.currentClient = null;
          this.clientContracts = [];
          this.clientPayments = [];
        }
      });
  }

  loadClientPortfolio(clientId: number): void {
    forkJoin({
      contracts: this.api.getContracts({ page: 1, pageSize: 20, clientId }),
      payments: this.api.getPayments({ page: 1, pageSize: 10, clientId })
    })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(({ contracts, payments }) => {
        this.clientContracts = contracts.items;
        this.clientPayments = payments.items;
      });
  }

  openHireModal(): void {
    if (!this.ensureCashOpen()) return;
    const defaultService = this.services[0]?.serviceId ?? 0;
    const defaultMethod = this.paymentMethods[0]?.methodPaymentId ?? 0;

    if (this.currentClient) {
      this.hireForm.reset({
        name: this.currentClient.name,
        lastname: this.currentClient.lastname,
        identification: this.currentClient.identification,
        email: this.currentClient.email,
        phoneNumber: this.currentClient.phoneNumber,
        address: this.currentClient.address,
        referenceAddress: this.currentClient.referenceAddress,
        serviceId: defaultService,
        methodPaymentId: defaultMethod
      });
    } else {
      const typedId = /^\d{10,13}$/.test(this.identificationSearch.value.trim())
        ? this.identificationSearch.value.trim()
        : '';
      this.hireForm.reset({
        name: '',
        lastname: '',
        identification: typedId,
        email: '',
        phoneNumber: '',
        address: '',
        referenceAddress: '',
        serviceId: defaultService,
        methodPaymentId: defaultMethod
      });
    }
    this.hireModalOpen = true;
  }

  submitHire(): void {
    if (this.hireForm.invalid) {
      this.hireForm.markAllAsTouched();
      return;
    }

    const v = this.hireForm.getRawValue();
    this.api
      .hireService({
        client: {
          name: v.name,
          lastname: v.lastname,
          identification: v.identification,
          email: v.email,
          phoneNumber: v.phoneNumber,
          address: v.address,
          referenceAddress: v.referenceAddress
        },
        serviceId: Number(v.serviceId),
        methodPaymentId: Number(v.methodPaymentId)
      })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((contract) => {
        this.hireModalOpen = false;
        this.identificationSearch.setValue(contract.clientIdentification, { emitEvent: false });
        this.lookupClient(contract.clientIdentification, false);
      });
  }

  openPaymentModal(contract: ContractDto): void {
    if (!this.ensureCashOpen()) return;
    this.selectedContract = contract;
    this.paymentForm.reset({ amount: contract.price });
    this.paymentModalOpen = true;
  }

  submitPayment(): void {
    if (!this.selectedContract || this.paymentForm.invalid) {
      this.paymentForm.markAllAsTouched();
      return;
    }

    const contract = this.selectedContract;
    this.api
      .registerPayment(contract.contractId, Number(this.paymentForm.controls.amount.value))
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(() => {
        this.paymentModalOpen = false;
        this.loadClientPortfolio(contract.clientId);
      });
  }

  openChangeServiceModal(contract: ContractDto): void {
    if (!this.ensureCashOpen()) return;
    this.selectedContract = contract;
    const alternative = this.services.find((s) => s.serviceId !== contract.serviceId)?.serviceId ?? 0;
    this.changeServiceForm.reset({ serviceId: alternative });
    this.changeServiceModalOpen = true;
  }

  availableUpgradeDowngradeServices(): ServiceDto[] {
    if (!this.selectedContract) return this.services;
    return this.services.filter(
      (s) => s.serviceId !== this.selectedContract?.serviceId && s.speedMbps !== this.selectedContract?.speedMbps
    );
  }

  submitChangeService(): void {
    if (!this.selectedContract || this.changeServiceForm.invalid) {
      this.changeServiceForm.markAllAsTouched();
      return;
    }

    const contract = this.selectedContract;
    this.api
      .changeContractService(contract.contractId, Number(this.changeServiceForm.controls.serviceId.value))
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(() => {
        this.changeServiceModalOpen = false;
        this.loadClientPortfolio(contract.clientId);
      });
  }

  openChangeMethodModal(contract: ContractDto): void {
    if (!this.ensureCashOpen()) return;
    this.selectedContract = contract;
    const alternative =
      this.paymentMethods.find((m) => m.methodPaymentId !== contract.methodPaymentId)?.methodPaymentId ??
      contract.methodPaymentId;
    this.changeMethodForm.reset({ methodPaymentId: alternative });
    this.changeMethodModalOpen = true;
  }

  submitChangeMethod(): void {
    if (!this.selectedContract || this.changeMethodForm.invalid) {
      this.changeMethodForm.markAllAsTouched();
      return;
    }

    const contract = this.selectedContract;
    this.api
      .changeContractPaymentMethod(contract.contractId, Number(this.changeMethodForm.controls.methodPaymentId.value))
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(() => {
        this.changeMethodModalOpen = false;
        this.loadClientPortfolio(contract.clientId);
      });
  }

  cancelContractAction(contract: ContractDto): void {
    if (!this.ensureCashOpen()) return;
    if (!window.confirm(`¿Confirma cancelar el contrato #${contract.contractId} (${contract.serviceName})?`)) {
      return;
    }
    this.api
      .cancelContract(contract.contractId)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(() => this.loadClientPortfolio(contract.clientId));
  }

  isContractOperable(contract: ContractDto): boolean {
    return contract.statusId === 'VIG' || contract.statusId === 'REN';
  }

  private ensureCashOpen(): boolean {
    if (this.openCash) return true;
    this.notify.warning('Primero debe abrir una de sus cajas asignadas.');
    return false;
  }
}
