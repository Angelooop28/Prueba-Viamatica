import {
  HttpErrorResponse,
  HttpEvent,
  HttpHandler,
  HttpInterceptor,
  HttpRequest,
  HttpResponse
} from '@angular/common/http';
import { Injectable } from '@angular/core';
import { Observable, catchError, finalize, tap, throwError } from 'rxjs';
import { ProblemDetailsResponse } from '../models/api.models';
import { AuthService, SILENT_ERROR, SKIP_LOADER, SUCCESS_MESSAGE } from '../services/auth.service';
import { LoadingService } from '../services/loading.service';
import { NotificationService } from '../services/notification.service';

@Injectable()
export class ApiHttpInterceptor implements HttpInterceptor {
  constructor(
    private readonly auth: AuthService,
    private readonly loading: LoadingService,
    private readonly notify: NotificationService
  ) {}

  intercept(req: HttpRequest<unknown>, next: HttpHandler): Observable<HttpEvent<unknown>> {
    const token = this.auth.token;
    const isAuthLogin = req.url.includes('/api/auth/login');
    const skipLoader = req.context.get(SKIP_LOADER);

    const request = token && !isAuthLogin
      ? req.clone({ setHeaders: { Authorization: `Bearer ${token}` } })
      : req;

    if (!skipLoader) {
      this.loading.begin();
    }

    return next.handle(request).pipe(
      tap((event) => {
        if (event instanceof HttpResponse) {
          const successMsg = req.context.get(SUCCESS_MESSAGE);
          if (successMsg) {
            this.notify.success(successMsg);
          }
        }
      }),
      catchError((err: HttpErrorResponse) => {
        if (!req.context.get(SILENT_ERROR)) {
          const message = this.extractErrorMessage(err);
          if (err.status === 401 && !isAuthLogin) {
            this.notify.warning('Su sesión ha expirado. Inicie sesión nuevamente.');
            this.auth.forceLogout();
          } else if (err.status === 409) {
            this.notify.warning(message, 'Conflicto');
          } else {
            this.notify.error(message, err.status === 403 ? 'Acceso restringido' : 'Error');
          }
        }
        return throwError(() => err);
      }),
      finalize(() => {
        if (!skipLoader) {
          this.loading.end();
        }
      })
    );
  }

  private extractErrorMessage(err: HttpErrorResponse): string {
    if (err.status === 0) {
      return 'No fue posible conectar con el servidor. Verifique la disponibilidad del servicio.';
    }
    const body = err.error as ProblemDetailsResponse | null;
    if (body && typeof body === 'object') {
      if (body.errors) {
        const firstKey = Object.keys(body.errors)[0];
        if (firstKey && body.errors[firstKey]?.length) {
          return body.errors[firstKey][0];
        }
      }
      if (body.detail) {
        return body.detail;
      }
      if (body.title) {
        return body.title;
      }
    }
    return 'No se pudo completar la operación solicitada.';
  }
}
