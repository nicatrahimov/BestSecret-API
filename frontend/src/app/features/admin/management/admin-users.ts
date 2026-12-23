import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { TranslocoPipe } from '@jsverse/transloco';
import { AdminApi } from '../admin-api';
import { AdminLanguage } from '../admin-language';
import { AdminUser } from '../management-models';
import { AdminEditorFocus, AdminFeedback, AdminLoadState, AdminOperation } from './management-ui';

@Component({
  imports: [
    ReactiveFormsModule,
    RouterLink,
    TranslocoPipe,
    AdminEditorFocus,
    AdminFeedback,
    AdminLoadState,
  ],
  providers: [AdminOperation],
  templateUrl: './admin-users.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AdminUsers {
  private readonly api = inject(AdminApi);
  private readonly fb = inject(NonNullableFormBuilder);
  private readonly language = inject(AdminLanguage);
  protected readonly operation = inject(AdminOperation);
  protected readonly users = rxResource({ stream: () => this.api.users() });
  protected readonly date = (value: string) => new Date(value);
  protected readonly identity = this.api.identity;
  protected readonly creating = signal(false);
  protected readonly passwordUser = signal<AdminUser | null>(null);
  protected readonly dates = computed(
    () =>
      new Intl.DateTimeFormat(this.language.active() === 'en' ? 'en-GB' : 'az-AZ', {
        dateStyle: 'medium',
        timeStyle: 'short',
      }),
  );
  protected readonly form = this.fb.group({
    username: ['', [Validators.required, Validators.pattern(/^[A-Za-z0-9._-]{3,50}$/)]],
    password: ['', [Validators.required, Validators.minLength(10), Validators.maxLength(128)]],
  });
  protected readonly resetForm = this.fb.group({
    password: ['', [Validators.required, Validators.minLength(10), Validators.maxLength(128)]],
    confirmation: ['', Validators.required],
  });

  canLeave() {
    return (
      !this.operation.busy() &&
      ((!this.form.dirty && !this.resetForm.dirty) ||
        this.operation.confirm('admin.editor.discard'))
    );
  }

  protected openCreate() {
    if (!this.canLeave()) return;
    this.closeEditors();
    this.creating.set(true);
    this.operation.reset();
  }

  protected openPassword(user: AdminUser) {
    if (!this.canLeave() || user.id === this.identity()?.id) return;
    this.closeEditors();
    this.passwordUser.set(user);
    this.operation.reset();
  }

  protected cancel() {
    if (!this.canLeave()) return;
    this.closeEditors();
    this.operation.reset();
  }

  protected create() {
    const { username, password } = this.form.getRawValue();
    if (this.form.invalid) {
      this.operation.invalid('admin.management.userInvalid');
      return;
    }
    this.operation.run(this.api.createUser(username.trim(), password), () => {
      this.closeEditors();
      this.users.reload();
    });
  }

  protected changePassword() {
    const user = this.passwordUser();
    const { password, confirmation } = this.resetForm.getRawValue();
    if (!user || user.id === this.identity()?.id) return;
    if (this.resetForm.invalid || password !== confirmation) {
      this.operation.invalid('admin.management.passwordInvalid');
      return;
    }
    if (!this.operation.confirm('admin.management.resetConfirm', user.username)) return;
    this.operation.run(
      this.api.setUserPassword(user.id, password),
      () => this.closeEditors(),
      'admin.management.passwordSaved',
    );
  }

  protected remove(user: AdminUser) {
    if (
      user.id === this.identity()?.id ||
      this.operation.busy() ||
      !this.operation.confirm('admin.management.deleteUser', user.username)
    )
      return;
    this.operation.run(
      this.api.deleteUser(user.id),
      () => {
        if (this.passwordUser()?.id === user.id) this.closeEditors();
        this.users.reload();
      },
      'admin.management.deleted',
    );
  }

  private closeEditors() {
    this.creating.set(false);
    this.passwordUser.set(null);
    this.form.reset();
    this.resetForm.reset();
  }
}
