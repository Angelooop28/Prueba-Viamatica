import { HttpClient, HttpContext, HttpContextToken } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { Router } from '@angular/router';
import { BehaviorSubject, Observable, catchError, finalize, of, tap } from 'rxjs';
import {
  LoginRequest,
  LoginResponse,
  RecoverPasswordRequest,
  UserProfile,
  UserRole
} from '../models/api.models';

export const SUCCESS_MESSAGE = new HttpContextToken<string | null>(() => null);
export const SILENT_ERROR = new HttpContextToken<boolean>(() => false);
export const SKIP_LOADER = new HttpContextToken<boolean>(() => false);

export function withToast(message: string): HttpContext {
  return new HttpContext().set(SUCCESS_MESSAGE, message);
}

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly tokenKey = 'isp_auth_token';
  private readonly expiresKey = 'isp_auth_expires';
  private readonly userKey = 'isp_auth_user';

  private readonly userSubject = new BehaviorSubject<UserProfile | null>(this.loadStoredUser());
  readonly user$ = this.userSubject.asObservable();

  constructor(
    private readonly http: HttpClient,
    private readonly router: Router
  ) {}

  get token(): string | null {
    const token = localStorage.getItem(this.tokenKey);
    const expires = localStorage.getItem(this.expiresKey);
    if (!token || !expires) {
      return null;
    }
    if (new Date(expires).getTime() <= Date.now()) {
      this.clearStorage();
      return null;
    }
    return token;
  }

  get currentUser(): UserProfile | null {
    return this.userSubject.value;
  }

  get isAuthenticated(): boolean {
    return this.token !== null && this.userSubject.value !== null;
  }

  hasRole(roles: UserRole[]): boolean {
    const user = this.userSubject.value;
    return user !== null && roles.includes(user.role);
  }

  login(payload: LoginRequest): Observable<LoginResponse> {
    return this.http.post<LoginResponse>('/api/auth/login', payload).pipe(
      tap((res) => {
        localStorage.setItem(this.tokenKey, res.token);
        localStorage.setItem(this.expiresKey, res.expiresAt);
        localStorage.setItem(this.userKey, JSON.stringify(res.user));
        this.userSubject.next(res.user);
      })
    );
  }

  recoverPassword(payload: RecoverPasswordRequest): Observable<{ message: string }> {
    return this.http.post<{ message: string }>(
      '/api/auth/recover-password',
      payload,
      { context: withToast('Contraseña actualizada. Ya puede iniciar sesión.') }
    );
  }

  logout(): void {
    if (!this.token) {
      this.clearAndRedirect();
      return;
    }

    this.http
      .post('/api/auth/logout', {}, { context: new HttpContext().set(SILENT_ERROR, true) })
      .pipe(
        catchError(() => of(null)),
        finalize(() => this.clearAndRedirect())
      )
      .subscribe();
  }

  forceLogout(): void {
    this.clearAndRedirect();
  }

  private clearAndRedirect(): void {
    this.clearStorage();
    void this.router.navigate(['/auth/login']);
  }

  private clearStorage(): void {
    localStorage.removeItem(this.tokenKey);
    localStorage.removeItem(this.expiresKey);
    localStorage.removeItem(this.userKey);
    this.userSubject.next(null);
  }

  private loadStoredUser(): UserProfile | null {
    const raw = localStorage.getItem(this.userKey);
    const expires = localStorage.getItem(this.expiresKey);
    if (!raw || !expires || new Date(expires).getTime() <= Date.now()) {
      return null;
    }
    try {
      return JSON.parse(raw) as UserProfile;
    } catch {
      return null;
    }
  }
}
