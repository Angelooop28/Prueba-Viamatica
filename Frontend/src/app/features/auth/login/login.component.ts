import { Component, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AbstractControl, FormBuilder, ValidationErrors, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { AuthService } from '../../../core/services/auth.service';
import { NotificationService } from '../../../core/services/notification.service';
import { ThemeService } from '../../../core/services/theme.service';
import { ISP_VALIDATORS } from '../../../shared/utils/validation.utils';

function passwordsMatchValidator(group: AbstractControl): ValidationErrors | null {
  const next = group.get('newPassword')?.value as string | undefined;
  const confirm = group.get('confirmPassword')?.value as string | undefined;
  return next && confirm && next !== confirm ? { mismatch: true } : null;
}

@Component({
  selector: 'app-login',
  templateUrl: './login.component.html'
})
export class LoginComponent {
  private readonly destroyRef = inject(DestroyRef);
  private readonly fb = inject(FormBuilder);

  showPassword = false;
  recoverModalOpen = false;

  readonly loginForm = this.fb.nonNullable.group({
    username: ['', [Validators.required, Validators.minLength(4), Validators.maxLength(20)]],
    password: ['', [Validators.required, Validators.minLength(6), Validators.maxLength(30)]]
  });

  readonly recoverForm = this.fb.nonNullable.group(
    {
      username: ['', [Validators.required, Validators.minLength(4), Validators.maxLength(20)]],
      identification: ['', ISP_VALIDATORS.identification],
      email: ['', ISP_VALIDATORS.email],
      newPassword: ['', ISP_VALIDATORS.password],
      confirmPassword: ['', [Validators.required]]
    },
    { validators: passwordsMatchValidator }
  );

  constructor(
    public readonly theme: ThemeService,
    private readonly auth: AuthService,
    private readonly notify: NotificationService,
    private readonly router: Router
  ) {}

  submitLogin(): void {
    if (this.loginForm.invalid) {
      this.loginForm.markAllAsTouched();
      return;
    }

    this.auth
      .login(this.loginForm.getRawValue())
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (res) => {
          this.notify.success(`Bienvenido, ${res.user.username}`);
          void this.router.navigate(['/welcome']);
        }
      });
  }

  openRecover(): void {
    this.recoverForm.reset();
    const typedUsername = this.loginForm.controls.username.value;
    if (typedUsername) {
      this.recoverForm.controls.username.setValue(typedUsername);
    }
    this.recoverModalOpen = true;
  }

  submitRecover(): void {
    if (this.recoverForm.invalid) {
      this.recoverForm.markAllAsTouched();
      return;
    }

    this.auth
      .recoverPassword(this.recoverForm.getRawValue())
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.recoverModalOpen = false;
        }
      });
  }

  fillDemo(username: string, password: string): void {
    this.loginForm.setValue({ username, password });
  }
}
