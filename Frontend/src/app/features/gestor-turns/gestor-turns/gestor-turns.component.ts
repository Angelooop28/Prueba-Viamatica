import { Component, DestroyRef, OnInit, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormBuilder, Validators } from '@angular/forms';
import { forkJoin } from 'rxjs';
import {
  AttentionTypeDto,
  CashDto,
  TurnDto,
  UserDto
} from '../../../core/models/api.models';
import { IspApiService } from '../../../core/services/isp-api.service';
import { NotificationService } from '../../../core/services/notification.service';
import { ISP_VALIDATORS } from '../../../shared/utils/validation.utils';

function todayIso(): string {
  const now = new Date();
  const y = now.getFullYear();
  const m = String(now.getMonth() + 1).padStart(2, '0');
  const d = String(now.getDate()).padStart(2, '0');
  return `${y}-${m}-${d}`;
}

@Component({
  selector: 'app-gestor-turns',
  templateUrl: './gestor-turns.component.html'
})
export class GestorTurnsComponent implements OnInit {
  private readonly destroyRef = inject(DestroyRef);
  private readonly fb = inject(FormBuilder);

  cashes: CashDto[] = [];
  cashiers: UserDto[] = [];
  attentionTypes: AttentionTypeDto[] = [];
  pendingUsers: UserDto[] = [];

  turns: TurnDto[] = [];
  turnsTotal = 0;
  turnsPage = 1;
  readonly turnsPageSize = 8;
  turnDateFilter = todayIso();
  turnCashFilter = 0;

  selectedCashierByCash: Record<number, number> = {};
  lastGeneratedTurn: TurnDto | null = null;

  pendingUserModalOpen = false;
  newCashModalOpen = false;

  readonly turnForm = this.fb.nonNullable.group({
    cashId: [0, [Validators.required, Validators.min(1)]],
    attentionTypeId: ['AC', [Validators.required]]
  });

  readonly pendingUserForm = this.fb.nonNullable.group({
    username: ['', ISP_VALIDATORS.username],
    email: ['', ISP_VALIDATORS.email],
    identification: ['', ISP_VALIDATORS.identification],
    password: ['', ISP_VALIDATORS.password],
    role: ['CAJERO' as 'GESTOR' | 'CAJERO', [Validators.required]]
  });

  readonly newCashForm = this.fb.nonNullable.group({
    cashDescription: ['', [Validators.required, Validators.minLength(3), Validators.maxLength(50)]]
  });

  constructor(
    private readonly api: IspApiService,
    private readonly notify: NotificationService
  ) {}

  ngOnInit(): void {
    this.loadInitial();
    this.loadTurns();
  }

  loadInitial(): void {
    forkJoin({
      cashes: this.api.getCashes(),
      cashiers: this.api.getActiveCashiers(),
      types: this.api.getAttentionTypes(),
      pending: this.api.getMyPendingUsers()
    })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(({ cashes, cashiers, types, pending }) => {
        this.cashes = cashes;
        this.cashiers = cashiers;
        this.attentionTypes = types;
        this.pendingUsers = pending;

        if (cashes.length > 0 && this.turnForm.controls.cashId.value === 0) {
          const firstWithCashier = cashes.find((c) => c.cashiers.length > 0) ?? cashes[0];
          this.turnForm.controls.cashId.setValue(firstWithCashier.cashId);
        }
        if (types.length > 0) {
          this.turnForm.controls.attentionTypeId.setValue(types[0].attentionTypeId);
        }
      });
  }

  loadTurns(): void {
    this.api
      .getTurns({
        page: this.turnsPage,
        pageSize: this.turnsPageSize,
        date: this.turnDateFilter || undefined,
        cashId: this.turnCashFilter > 0 ? this.turnCashFilter : undefined
      })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((res) => {
        this.turns = res.items;
        this.turnsTotal = res.totalCount;
      });
  }

  availableCashiersFor(cash: CashDto): UserDto[] {
    const assignedIds = new Set(cash.cashiers.map((c) => c.userId));
    return this.cashiers.filter((u) => !assignedIds.has(u.userId));
  }

  assignCashier(cash: CashDto): void {
    const userId = Number(this.selectedCashierByCash[cash.cashId] ?? 0);
    if (!userId) {
      this.notify.warning('Seleccione un cajero activo para asignarlo.');
      return;
    }

    this.api
      .assignCashier(cash.cashId, userId)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(() => {
        this.selectedCashierByCash[cash.cashId] = 0;
        this.loadInitial();
      });
  }

  unassignCashier(cash: CashDto, userId: number): void {
    this.api
      .unassignCashier(cash.cashId, userId)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(() => this.loadInitial());
  }

  submitTurn(): void {
    if (this.turnForm.invalid) {
      this.turnForm.markAllAsTouched();
      return;
    }

    const { cashId, attentionTypeId } = this.turnForm.getRawValue();
    this.api
      .createTurn(Number(cashId), attentionTypeId)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((turn) => {
        this.lastGeneratedTurn = turn;
        this.notify.success(`Turno ${turn.description} asignado a ${turn.cashDescription}.`, 'Turno generado');
        this.turnsPage = 1;
        this.loadTurns();
      });
  }

  cancelTurn(turn: TurnDto): void {
    this.api
      .cancelTurn(turn.turnId)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(() => this.loadTurns());
  }

  openPendingUserModal(): void {
    this.pendingUserForm.reset({
      username: '',
      email: '',
      identification: '',
      password: '',
      role: 'CAJERO'
    });
    this.pendingUserModalOpen = true;
  }

  submitPendingUser(): void {
    if (this.pendingUserForm.invalid) {
      this.pendingUserForm.markAllAsTouched();
      return;
    }

    this.api
      .createUser(
        this.pendingUserForm.getRawValue(),
        'Solicitud creada en estado PENDIENTE. Un Administrador deberá aprobarla.'
      )
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(() => {
        this.pendingUserModalOpen = false;
        this.loadInitial();
      });
  }

  openNewCashModal(): void {
    this.newCashForm.reset({ cashDescription: '' });
    this.newCashModalOpen = true;
  }

  submitNewCash(): void {
    if (this.newCashForm.invalid) {
      this.newCashForm.markAllAsTouched();
      return;
    }

    this.api
      .createCash(this.newCashForm.controls.cashDescription.value)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(() => {
        this.newCashModalOpen = false;
        this.loadInitial();
      });
  }
}
