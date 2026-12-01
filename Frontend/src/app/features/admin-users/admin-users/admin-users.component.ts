import { Component, DestroyRef, OnInit, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormBuilder, FormControl, Validators } from '@angular/forms';
import { debounceTime, distinctUntilChanged } from 'rxjs';
import { BulkImportResult, UserDto } from '../../../core/models/api.models';
import { IspApiService } from '../../../core/services/isp-api.service';
import { NotificationService } from '../../../core/services/notification.service';
import { ISP_PATTERNS, ISP_VALIDATORS, triggerBlobDownload } from '../../../shared/utils/validation.utils';

@Component({
  selector: 'app-admin-users',
  templateUrl: './admin-users.component.html'
})
export class AdminUsersComponent implements OnInit {
  private readonly destroyRef = inject(DestroyRef);
  private readonly fb = inject(FormBuilder);

  users: UserDto[] = [];
  totalCount = 0;
  page = 1;
  readonly pageSize = 10;

  readonly searchControl = new FormControl('', { nonNullable: true });
  roleFilter = '';
  statusFilter = '';

  userModalOpen = false;
  editingUser: UserDto | null = null;

  bulkModalOpen = false;
  selectedFile: File | null = null;
  bulkResult: BulkImportResult | null = null;

  readonly userForm = this.fb.nonNullable.group({
    username: ['', ISP_VALIDATORS.username],
    email: ['', ISP_VALIDATORS.email],
    identification: ['', ISP_VALIDATORS.identification],
    password: ['', ISP_VALIDATORS.password],
    role: ['CAJERO' as 'GESTOR' | 'CAJERO', [Validators.required]]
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
        this.loadUsers();
      });

    this.loadUsers();
  }

  loadUsers(): void {
    this.api
      .getUsers({
        page: this.page,
        pageSize: this.pageSize,
        search: this.searchControl.value.trim() || undefined,
        role: this.roleFilter || undefined,
        statusId: this.statusFilter || undefined
      })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((res) => {
        this.users = res.items;
        this.totalCount = res.totalCount;
      });
  }

  onFilterChange(): void {
    this.page = 1;
    this.loadUsers();
  }

  onPageChange(nextPage: number): void {
    this.page = nextPage;
    this.loadUsers();
  }

  openCreate(): void {
    this.editingUser = null;
    this.userForm.reset({
      username: '',
      email: '',
      identification: '',
      password: '',
      role: 'CAJERO'
    });
    this.userForm.controls.username.enable();
    this.userForm.controls.password.setValidators(ISP_VALIDATORS.password);
    this.userForm.controls.password.updateValueAndValidity();
    this.userModalOpen = true;
  }

  openEdit(user: UserDto): void {
    this.editingUser = user;
    this.userForm.reset({
      username: user.username,
      email: user.email,
      identification: user.identification,
      password: '',
      role: user.role === 'GESTOR' ? 'GESTOR' : 'CAJERO'
    });
    this.userForm.controls.username.disable();
    this.userForm.controls.password.setValidators([
      Validators.minLength(8),
      Validators.maxLength(30),
      Validators.pattern(ISP_PATTERNS.password)
    ]);
    this.userForm.controls.password.updateValueAndValidity();
    this.userModalOpen = true;
  }

  submitUser(): void {
    if (this.userForm.invalid) {
      this.userForm.markAllAsTouched();
      return;
    }

    const raw = this.userForm.getRawValue();
    if (this.editingUser) {
      this.api
        .updateUser(this.editingUser.userId, {
          email: raw.email,
          identification: raw.identification,
          role: raw.role,
          password: raw.password || undefined
        })
        .pipe(takeUntilDestroyed(this.destroyRef))
        .subscribe(() => {
          this.userModalOpen = false;
          this.loadUsers();
        });
    } else {
      this.api
        .createUser(raw)
        .pipe(takeUntilDestroyed(this.destroyRef))
        .subscribe(() => {
          this.userModalOpen = false;
          this.loadUsers();
        });
    }
  }

  approve(user: UserDto): void {
    this.api
      .approveUser(user.userId)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(() => this.loadUsers());
  }

  changeStatus(user: UserDto, statusId: string): void {
    this.api
      .changeUserStatus(user.userId, statusId)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(() => this.loadUsers());
  }

  remove(user: UserDto): void {
    if (!window.confirm(`¿Desea eliminar lógicamente al usuario ${user.username}?`)) {
      return;
    }
    this.api
      .deleteUser(user.userId)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(() => this.loadUsers());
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
      .downloadUsersTemplate()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((blob) => triggerBlobDownload(blob, 'plantilla_usuarios.xlsx'));
  }

  uploadBulk(): void {
    if (!this.selectedFile) {
      this.notify.warning('Seleccione un archivo .xlsx o .csv antes de importar.');
      return;
    }

    this.api
      .bulkImportUsers(this.selectedFile)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((res) => {
        this.bulkResult = res;
        this.loadUsers();
      });
  }
}
