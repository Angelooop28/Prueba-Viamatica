import { HttpClient } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { BehaviorSubject, Observable, tap } from 'rxjs';
import { MenuItem } from '../models/api.models';

@Injectable({ providedIn: 'root' })
export class MenuService {
  private readonly itemsSubject = new BehaviorSubject<MenuItem[]>([]);
  readonly items$ = this.itemsSubject.asObservable();

  constructor(private readonly http: HttpClient) {}

  loadMyMenu(): Observable<MenuItem[]> {
    return this.http
      .get<MenuItem[]>('/api/menus/my-menu')
      .pipe(tap((items) => this.itemsSubject.next(items)));
  }

  clear(): void {
    this.itemsSubject.next([]);
  }
}
