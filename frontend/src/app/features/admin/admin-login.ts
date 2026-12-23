import { HttpErrorResponse } from '@angular/common/http';
import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  ElementRef,
  inject,
  signal,
  viewChild,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { TranslocoPipe } from '@jsverse/transloco';
import { finalize, switchMap } from 'rxjs';
import { AdminApi } from './admin-api';
import { adminSections } from './admin-sections';

@Component({
  imports: [ReactiveFormsModule, TranslocoPipe],
  template: `
    <section class="admin-card admin-login">
      <h1>{{ 'admin.login' | transloco }}</h1>
      <p>{{ 'admin.loginDescription' | transloco }}</p>
      <form [formGroup]="form" (ngSubmit)="signIn()">
        <label>
          {{ 'admin.username' | transloco }}
          <input
            #usernameInput
            formControlName="username"
            autocomplete="username"
            required
            maxlength="50"
          />
        </label>
        <label>
          {{ 'admin.password' | transloco }}
          <input
            #passwordInput
            type="password"
            formControlName="password"
            autocomplete="current-password"
            required
            maxlength="128"
          />
        </label>
        @if (message(); as key) {
          <p class="admin-alert" role="alert">{{ key | transloco }}</p>
        }
        <button type="submit" class="admin-button admin-button--primary" [disabled]="pending()">
          {{ (pending() ? 'admin.signingIn' : 'admin.signIn') | transloco }}
        </button>
      </form>
    </section>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AdminLogin {
  private readonly api = inject(AdminApi);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);
  private readonly usernameInput =
    viewChild.required<ElementRef<HTMLInputElement>>('usernameInput');
  private readonly passwordInput =
    viewChild.required<ElementRef<HTMLInputElement>>('passwordInput');
  protected readonly pending = signal(false);
  protected readonly message = signal(
    this.route.snapshot.queryParamMap.has('unavailable')
      ? 'admin.requestFailed'
      : this.route.snapshot.queryParamMap.has('expired')
        ? 'admin.expired'
        : '',
  );
  protected readonly form = inject(NonNullableFormBuilder).group({
    username: ['', [Validators.required, Validators.maxLength(50)]],
    password: ['', [Validators.required, Validators.maxLength(128)]],
  });

  protected signIn() {
    if (this.pending()) return;
    const { username, password } = this.form.getRawValue();
    if (!username.trim()) {
      this.message.set('admin.usernameRequired');
      this.usernameInput().nativeElement.focus();
      return;
    }
    if (!password) {
      this.message.set('admin.passwordRequired');
      this.passwordInput().nativeElement.focus();
      return;
    }
    if (this.form.invalid) return;
    this.message.set('');
    this.pending.set(true);
    this.api
      .login(username.trim(), password)
      .pipe(
        switchMap(() => this.api.checkSession()),
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.pending.set(false)),
      )
      .subscribe({
        next: (identity) => {
          this.form.controls.password.reset();
          if (!identity) {
            this.message.set('admin.cookieUnavailable');
            return;
          }
          const target = this.route.snapshot.queryParamMap.get('returnUrl') ?? '';
          const [path] = target.split(/[?#]/);
          void this.router.navigateByUrl(
            adminSections.some((section) => path === '/admin/' + section.path) ||
              /^\/admin\/products\/(new|[a-f0-9-]{36})$/i.test(path)
              ? target
              : '/admin/dashboard',
            { replaceUrl: true },
          );
        },
        error: (error: HttpErrorResponse) => {
          this.message.set(
            error.status === 401
              ? 'admin.invalidLogin'
              : error.status === 429
                ? 'admin.rateLimited'
                : 'admin.requestFailed',
          );
        },
      });
  }
}
