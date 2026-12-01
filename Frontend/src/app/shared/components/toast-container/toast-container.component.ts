import { Component } from '@angular/core';
import { NotificationService, ToastKind } from '../../../core/services/notification.service';

@Component({
  selector: 'app-toast-container',
  template: `
    <div class="fixed right-4 top-4 z-50 flex w-full max-w-sm flex-col gap-2.5 pointer-events-none px-4 sm:px-0">
      <div
        *ngFor="let t of notify.toasts$ | async"
        class="pointer-events-auto flex items-start gap-3 rounded-xl border bg-white dark:bg-slate-800 p-4 shadow-lg transition-all"
        [ngClass]="borderClass(t.kind)">
        <div class="mt-0.5 flex h-5 w-5 shrink-0 items-center justify-center rounded-full" [ngClass]="iconBgClass(t.kind)">
          <svg *ngIf="t.kind === 'success'" class="h-3.5 w-3.5 text-emerald-600 dark:text-emerald-400" viewBox="0 0 20 20" fill="currentColor">
            <path fill-rule="evenodd" d="M16.704 5.29a1 1 0 010 1.42l-7.5 7.5a1 1 0 01-1.414 0l-3.5-3.5a1 1 0 111.414-1.42l2.793 2.794 6.793-6.794a1 1 0 011.414 0z" clip-rule="evenodd"/>
          </svg>
          <svg *ngIf="t.kind === 'error'" class="h-3.5 w-3.5 text-red-600 dark:text-red-400" viewBox="0 0 20 20" fill="currentColor">
            <path fill-rule="evenodd" d="M10 18a8 8 0 100-16 8 8 0 000 16zm3.536-10.95a1 1 0 00-1.414-1.414L10 7.758 7.879 5.636A1 1 0 006.464 7.05L8.586 9.172l-2.122 2.121a1 1 0 101.415 1.415L10 10.586l2.121 2.122a1 1 0 001.415-1.415L11.414 9.172l2.122-2.122z" clip-rule="evenodd"/>
          </svg>
          <svg *ngIf="t.kind === 'warning' || t.kind === 'info'" class="h-3.5 w-3.5 text-amber-600 dark:text-amber-400" viewBox="0 0 20 20" fill="currentColor">
            <path fill-rule="evenodd" d="M10 18a8 8 0 100-16 8 8 0 000 16zm-.75-11.25a.75.75 0 011.5 0v4.5a.75.75 0 01-1.5 0v-4.5zm.75 7.5a1 1 0 100-2 1 1 0 000 2z" clip-rule="evenodd"/>
          </svg>
        </div>
        <div class="min-w-0 flex-1">
          <p class="text-sm font-semibold text-slate-900 dark:text-slate-100">{{ t.title }}</p>
          <p class="mt-0.5 text-xs text-slate-600 dark:text-slate-300 leading-relaxed">{{ t.message }}</p>
        </div>
        <button
          type="button"
          (click)="notify.dismiss(t.id)"
          class="text-slate-400 hover:text-slate-600 dark:hover:text-slate-200">
          <span class="sr-only">Cerrar</span>
          <svg class="h-4 w-4" viewBox="0 0 20 20" fill="currentColor">
            <path d="M6.28 5.22a.75.75 0 00-1.06 1.06L8.94 10l-3.72 3.72a.75.75 0 101.06 1.06L10 11.06l3.72 3.72a.75.75 0 101.06-1.06L11.06 10l3.72-3.72a.75.75 0 00-1.06-1.06L10 8.94 6.28 5.22z"/>
          </svg>
        </button>
      </div>
    </div>
  `
})
export class ToastContainerComponent {
  constructor(public readonly notify: NotificationService) {}

  borderClass(kind: ToastKind): string {
    switch (kind) {
      case 'success':
        return 'border-emerald-200 dark:border-emerald-800/70';
      case 'error':
        return 'border-red-200 dark:border-red-800/70';
      case 'warning':
        return 'border-amber-200 dark:border-amber-800/70';
      default:
        return 'border-blue-200 dark:border-blue-800/70';
    }
  }

  iconBgClass(kind: ToastKind): string {
    switch (kind) {
      case 'success':
        return 'bg-emerald-100 dark:bg-emerald-950';
      case 'error':
        return 'bg-red-100 dark:bg-red-950';
      default:
        return 'bg-amber-100 dark:bg-amber-950';
    }
  }
}
