import { Component, EventEmitter, Input, Output } from '@angular/core';

@Component({
  selector: 'app-pagination',
  template: `
    <div *ngIf="totalCount > 0" class="flex flex-col sm:flex-row items-center justify-between gap-3 border-t border-slate-200 dark:border-slate-700 px-4 py-3">
      <p class="text-xs text-slate-500 dark:text-slate-400">
        Mostrando <span class="font-semibold text-slate-700 dark:text-slate-200">{{ startItem }}</span> -
        <span class="font-semibold text-slate-700 dark:text-slate-200">{{ endItem }}</span> de
        <span class="font-semibold text-slate-700 dark:text-slate-200">{{ totalCount }}</span> registros
      </p>
      <div class="flex items-center gap-2">
        <button
          type="button"
          class="isp-btn-secondary !px-3 !py-1.5 !text-xs"
          [disabled]="page <= 1"
          (click)="pageChange.emit(page - 1)">
          Anterior
        </button>
        <span class="text-xs font-medium text-slate-600 dark:text-slate-300 px-2">
          Página {{ page }} de {{ totalPages }}
        </span>
        <button
          type="button"
          class="isp-btn-secondary !px-3 !py-1.5 !text-xs"
          [disabled]="page >= totalPages"
          (click)="pageChange.emit(page + 1)">
          Siguiente
        </button>
      </div>
    </div>
  `
})
export class PaginationComponent {
  @Input() page = 1;
  @Input() pageSize = 10;
  @Input() totalCount = 0;
  @Output() pageChange = new EventEmitter<number>();

  get totalPages(): number {
    return Math.max(1, Math.ceil(this.totalCount / this.pageSize));
  }

  get startItem(): number {
    return (this.page - 1) * this.pageSize + 1;
  }

  get endItem(): number {
    return Math.min(this.totalCount, this.page * this.pageSize);
  }
}
