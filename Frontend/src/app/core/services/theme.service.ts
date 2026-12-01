import { Injectable } from '@angular/core';
import { BehaviorSubject } from 'rxjs';

export type ThemeMode = 'light' | 'dark';

@Injectable({ providedIn: 'root' })
export class ThemeService {
  private readonly storageKey = 'isp_theme_preference';
  private readonly modeSubject = new BehaviorSubject<ThemeMode>(this.resolveInitialMode());
  readonly mode$ = this.modeSubject.asObservable();

  constructor() {
    this.applyTheme(this.modeSubject.value);
  }

  get current(): ThemeMode {
    return this.modeSubject.value;
  }

  toggle(): void {
    const next: ThemeMode = this.modeSubject.value === 'dark' ? 'light' : 'dark';
    this.setMode(next);
  }

  setMode(mode: ThemeMode): void {
    localStorage.setItem(this.storageKey, mode);
    this.modeSubject.next(mode);
    this.applyTheme(mode);
  }

  private resolveInitialMode(): ThemeMode {
    const saved = localStorage.getItem(this.storageKey);
    if (saved === 'dark' || saved === 'light') {
      return saved;
    }
    return window.matchMedia('(prefers-color-scheme: dark)').matches ? 'dark' : 'light';
  }

  private applyTheme(mode: ThemeMode): void {
    const root = document.documentElement;
    if (mode === 'dark') {
      root.classList.add('dark');
    } else {
      root.classList.remove('dark');
    }
  }
}
