import { Component, DestroyRef, OnInit, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { WelcomeDto } from '../../../core/models/api.models';
import { IspApiService } from '../../../core/services/isp-api.service';

@Component({
  selector: 'app-welcome',
  templateUrl: './welcome.component.html'
})
export class WelcomeComponent implements OnInit {
  private readonly destroyRef = inject(DestroyRef);
  data: WelcomeDto | null = null;
  today = new Date();

  constructor(private readonly api: IspApiService) {}

  ngOnInit(): void {
    this.reload();
  }

  reload(): void {
    this.api
      .getWelcome()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((res) => {
        this.data = res;
      });
  }

  get attendedSubtitle(): string {
    switch (this.data?.user.role) {
      case 'CAJERO':
        return 'Turnos atendidos por usted hoy';
      case 'GESTOR':
        return 'Turnos generados por usted y ya atendidos';
      default:
        return 'Total global de turnos atendidos hoy';
    }
  }

  get primaryShortcut(): { label: string; route: string } {
    switch (this.data?.user.role) {
      case 'ADMIN':
        return { label: 'Abrir Dashboard Analítico', route: '/dashboard' };
      case 'GESTOR':
        return { label: 'Gestionar Turnos y Cajas', route: '/gestor/turns' };
      default:
        return { label: 'Ir a Procesos de Caja', route: '/cashier/operations' };
    }
  }
}
