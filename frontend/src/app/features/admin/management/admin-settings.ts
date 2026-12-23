import { ChangeDetectionStrategy, Component, effect, inject } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { TranslocoPipe } from '@jsverse/transloco';
import { AdminApi } from '../admin-api';
import { AdminFeedback, AdminLoadState, AdminOperation } from './management-ui';

@Component({
  imports: [ReactiveFormsModule, TranslocoPipe, AdminFeedback, AdminLoadState],
  providers: [AdminOperation],
  templateUrl: './admin-settings.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AdminSettings {
  private readonly api = inject(AdminApi);
  private readonly fb = inject(NonNullableFormBuilder);
  protected readonly operation = inject(AdminOperation);
  protected readonly settings = rxResource({ stream: () => this.api.settings() });
  protected readonly form = this.fb.group({
    whatsappNumber: ['', [Validators.required, Validators.pattern(/^[0-9]{8,15}$/)]],
    phoneDisplay: ['', Validators.maxLength(30)],
    email: ['', Validators.email],
    addressAz: ['', Validators.maxLength(300)],
    addressEn: ['', Validators.maxLength(300)],
    instagramUrl: '',
    facebookUrl: '',
    tiktokUrl: '',
  });
  protected readonly passwords = this.fb.group({
    currentPassword: ['', [Validators.required, Validators.maxLength(128)]],
    newPassword: ['', [Validators.required, Validators.minLength(10), Validators.maxLength(128)]],
    confirmation: ['', Validators.required],
  });

  constructor() {
    effect(() => {
      if (!this.settings.hasValue() || this.settings.isLoading() || this.form.dirty) return;
      const settings = this.settings.value();
      this.form.reset({
        whatsappNumber: settings.whatsappNumber,
        phoneDisplay: settings.phoneDisplay ?? '',
        email: settings.email ?? '',
        addressAz: settings.addressAz ?? '',
        addressEn: settings.addressEn ?? '',
        instagramUrl: settings.instagramUrl ?? '',
        facebookUrl: settings.facebookUrl ?? '',
        tiktokUrl: settings.tiktokUrl ?? '',
      });
    });
  }

  canLeave() {
    return (
      !this.operation.busy() &&
      ((!this.form.dirty && !this.passwords.dirty) ||
        this.operation.confirm('admin.editor.discard'))
    );
  }

  protected save() {
    if (this.form.invalid) {
      this.operation.invalid('admin.management.settingsInvalid');
      return;
    }
    const value = this.form.getRawValue();
    const text = (input: string) => input.trim() || null;
    this.operation.run(
      this.api.saveSettings({
        whatsappNumber: value.whatsappNumber.trim(),
        phoneDisplay: text(value.phoneDisplay),
        email: text(value.email),
        addressAz: text(value.addressAz),
        addressEn: text(value.addressEn),
        instagramUrl: text(value.instagramUrl),
        facebookUrl: text(value.facebookUrl),
        tiktokUrl: text(value.tiktokUrl),
      }),
      () => {
        this.form.markAsPristine();
        this.settings.reload();
      },
    );
  }

  protected changePassword() {
    const { currentPassword, newPassword, confirmation } = this.passwords.getRawValue();
    if (this.passwords.invalid || newPassword !== confirmation) {
      this.operation.invalid('admin.management.passwordInvalid');
      return;
    }
    this.operation.run(
      this.api.changeOwnPassword(currentPassword, newPassword),
      () => {
        this.passwords.reset();
      },
      'admin.management.passwordSaved',
    );
  }
}
