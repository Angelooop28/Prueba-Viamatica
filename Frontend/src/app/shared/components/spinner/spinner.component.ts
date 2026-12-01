import { Component } from '@angular/core';
import { LoadingService } from '../../../core/services/loading.service';

@Component({
  selector: 'app-spinner',
  template: `
    <div
      *ngIf="loading.isLoading$ | async"
      class="fixed inset-0 z-50 flex items-center justify-center bg-slate-900/25 dark:bg-slate-950/50 backdrop-blur-[1px]"
      aria-live="polite"
      aria-busy="true">
      <div class="isp-card flex items-center gap-3 px-5 py-3.5 shadow-lg">
        <span class="h-5 w-5 animate-spin rounded-full border-2 border-blue-600 border-t-transparent"></span>
        <span class="text-sm font-medium text-slate-700 dark:text-slate-200">Procesando solicitud...</span>
      </div>
    </div>
  `
})
export class SpinnerComponent {
  constructor(public readonly loading: LoadingService) {}
}
