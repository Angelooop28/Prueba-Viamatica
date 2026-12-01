import { Injectable } from '@angular/core';
import { BehaviorSubject, Observable, distinctUntilChanged, map } from 'rxjs';

@Injectable({ providedIn: 'root' })
export class LoadingService {
  private readonly activeRequestsSubject = new BehaviorSubject<number>(0);
  readonly isLoading$: Observable<boolean> = this.activeRequestsSubject.pipe(
    map((count) => count > 0),
    distinctUntilChanged()
  );

  begin(): void {
    this.activeRequestsSubject.next(this.activeRequestsSubject.value + 1);
  }

  end(): void {
    const next = Math.max(0, this.activeRequestsSubject.value - 1);
    this.activeRequestsSubject.next(next);
  }
}
