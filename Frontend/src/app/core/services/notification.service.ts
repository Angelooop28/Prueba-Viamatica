import { Injectable } from '@angular/core';
import { BehaviorSubject } from 'rxjs';

export type ToastKind = 'success' | 'error' | 'warning' | 'info';

export interface ToastMessage {
  id: number;
  kind: ToastKind;
  title: string;
  message: string;
}

@Injectable({ providedIn: 'root' })
export class NotificationService {
  private seq = 0;
  private readonly toastsSubject = new BehaviorSubject<ToastMessage[]>([]);
  readonly toasts$ = this.toastsSubject.asObservable();

  success(message: string, title = 'Operación exitosa'): void {
    this.push('success', title, message, 4000);
  }

  error(message: string, title = 'Atención'): void {
    this.push('error', title, message, 6000);
  }

  warning(message: string, title = 'Aviso'): void {
    this.push('warning', title, message, 5000);
  }

  info(message: string, title = 'Información'): void {
    this.push('info', title, message, 4000);
  }

  dismiss(id: number): void {
    this.toastsSubject.next(this.toastsSubject.value.filter((t) => t.id !== id));
  }

  private push(kind: ToastKind, title: string, message: string, ttlMs: number): void {
    const id = ++this.seq;
    const next = [...this.toastsSubject.value, { id, kind, title, message }];
    this.toastsSubject.next(next);
    window.setTimeout(() => this.dismiss(id), ttlMs);
  }
}
