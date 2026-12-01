import {
  AfterViewInit,
  Component,
  DestroyRef,
  ElementRef,
  OnDestroy,
  OnInit,
  ViewChild,
  inject
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormBuilder, Validators } from '@angular/forms';
import { Chart, registerables } from 'chart.js';
import { DashboardMetrics } from '../../../core/models/api.models';
import { IspApiService } from '../../../core/services/isp-api.service';
import { NotificationService } from '../../../core/services/notification.service';
import { ThemeService } from '../../../core/services/theme.service';

Chart.register(...registerables);

function toIsoDate(date: Date): string {
  const y = date.getFullYear();
  const m = String(date.getMonth() + 1).padStart(2, '0');
  const d = String(date.getDate()).padStart(2, '0');
  return `${y}-${m}-${d}`;
}

@Component({
  selector: 'app-dashboard',
  templateUrl: './dashboard.component.html'
})
export class DashboardComponent implements OnInit, AfterViewInit, OnDestroy {
  private readonly destroyRef = inject(DestroyRef);
  private readonly fb = inject(FormBuilder);

  @ViewChild('usersChart') usersCanvas?: ElementRef<HTMLCanvasElement>;
  @ViewChild('cashesChart') cashesCanvas?: ElementRef<HTMLCanvasElement>;
  @ViewChild('dailyChart') dailyCanvas?: ElementRef<HTMLCanvasElement>;

  private charts: Array<{ destroy(): void }> = [];
  private viewReady = false;
  metrics: DashboardMetrics | null = null;

  readonly filterForm = this.fb.nonNullable.group({
    startDate: [toIsoDate(new Date(Date.now() - 29 * 86400000)), [Validators.required]],
    endDate: [toIsoDate(new Date()), [Validators.required]]
  });

  constructor(
    private readonly api: IspApiService,
    private readonly notify: NotificationService,
    private readonly theme: ThemeService
  ) {}

  ngOnInit(): void {
    this.loadMetrics();
    this.theme.mode$
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(() => {
        if (this.viewReady && this.metrics) {
          this.renderCharts();
        }
      });
  }

  ngAfterViewInit(): void {
    this.viewReady = true;
    if (this.metrics) {
      this.renderCharts();
    }
  }

  ngOnDestroy(): void {
    this.destroyCharts();
  }

  applyFilter(): void {
    const { startDate, endDate } = this.filterForm.getRawValue();
    if (!startDate || !endDate || startDate > endDate) {
      this.notify.warning('Seleccione un rango válido (la fecha inicial no puede superar la final).');
      return;
    }
    this.loadMetrics();
  }

  setQuickRange(days: number): void {
    const end = new Date();
    const start = new Date(Date.now() - (days - 1) * 86400000);
    this.filterForm.setValue({ startDate: toIsoDate(start), endDate: toIsoDate(end) });
    this.loadMetrics();
  }

  private loadMetrics(): void {
    const { startDate, endDate } = this.filterForm.getRawValue();
    this.api
      .getDashboard(startDate, endDate)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((res) => {
        this.metrics = res;
        if (this.viewReady) {
          window.setTimeout(() => this.renderCharts(), 0);
        }
      });
  }

  private renderCharts(): void {
    if (!this.metrics) return;
    this.destroyCharts();

    const isDark = this.theme.current === 'dark';
    const textColor = isDark ? '#CBD5E1' : '#475569';
    const gridColor = isDark ? 'rgba(148, 163, 184, 0.14)' : 'rgba(148, 163, 184, 0.25)';

    if (this.usersCanvas?.nativeElement) {
      const u = this.metrics.users;
      this.charts.push(
        new Chart(this.usersCanvas.nativeElement, {
          type: 'doughnut',
          data: {
            labels: ['Activos', 'Inactivos', 'Pendientes', 'Bloqueados'],
            datasets: [
              {
                data: [u.active, u.inactive, u.pending, u.blocked],
                backgroundColor: ['#059669', '#64748B', '#D97706', '#DC2626'],
                borderWidth: 0
              }
            ]
          },
          options: {
            responsive: true,
            maintainAspectRatio: false,
            plugins: {
              legend: { position: 'bottom', labels: { color: textColor, boxWidth: 12, padding: 14 } }
            }
          }
        })
      );
    }

    if (this.cashesCanvas?.nativeElement) {
      const cashes = this.metrics.cashes;
      this.charts.push(
        new Chart(this.cashesCanvas.nativeElement, {
          type: 'bar',
          data: {
            labels: cashes.map((c) => c.description),
            datasets: [
              {
                label: 'Emitidos',
                data: cashes.map((c) => c.turnsTotal),
                backgroundColor: '#2563EB',
                borderRadius: 6
              },
              {
                label: 'Atendidos',
                data: cashes.map((c) => c.turnsAttended),
                backgroundColor: '#059669',
                borderRadius: 6
              }
            ]
          },
          options: {
            responsive: true,
            maintainAspectRatio: false,
            scales: {
              x: { ticks: { color: textColor }, grid: { display: false } },
              y: { beginAtZero: true, ticks: { color: textColor, precision: 0 }, grid: { color: gridColor } }
            },
            plugins: {
              legend: { position: 'bottom', labels: { color: textColor, boxWidth: 12 } }
            }
          }
        })
      );
    }

    if (this.dailyCanvas?.nativeElement) {
      const daily = this.metrics.turnsByDay;
      this.charts.push(
        new Chart(this.dailyCanvas.nativeElement, {
          type: 'line',
          data: {
            labels: daily.map((d) => d.date.slice(5)),
            datasets: [
              {
                label: 'Turnos emitidos',
                data: daily.map((d) => d.total),
                borderColor: '#2563EB',
                backgroundColor: 'rgba(37, 99, 235, 0.12)',
                fill: true,
                tension: 0.3
              },
              {
                label: 'Turnos atendidos',
                data: daily.map((d) => d.attended),
                borderColor: '#059669',
                backgroundColor: 'rgba(5, 150, 105, 0.08)',
                fill: true,
                tension: 0.3
              }
            ]
          },
          options: {
            responsive: true,
            maintainAspectRatio: false,
            scales: {
              x: { ticks: { color: textColor, maxTicksLimit: 10 }, grid: { display: false } },
              y: { beginAtZero: true, ticks: { color: textColor, precision: 0 }, grid: { color: gridColor } }
            },
            plugins: {
              legend: { position: 'bottom', labels: { color: textColor, boxWidth: 12 } }
            }
          }
        })
      );
    }
  }

  private destroyCharts(): void {
    this.charts.forEach((c) => c.destroy());
    this.charts = [];
  }
}
