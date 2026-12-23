import {
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  inject,
  signal,
} from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { TranslocoPipe } from '@jsverse/transloco';
import { AdminApi, AdminAudience } from '../admin-api';
import { AdminLanguage } from '../admin-language';
import { AdminEditorFocus, AdminFeedback, AdminLoadState, AdminOperation } from './management-ui';
import { ManagedImage } from './managed-image';

@Component({
  imports: [
    ReactiveFormsModule,
    TranslocoPipe,
    AdminEditorFocus,
    AdminFeedback,
    AdminLoadState,
    ManagedImage,
  ],
  providers: [AdminOperation],
  templateUrl: './admin-audiences.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AdminAudiences {
  private readonly api = inject(AdminApi);
  protected readonly language = inject(AdminLanguage);
  protected readonly operation = inject(AdminOperation);
  protected readonly audiences = rxResource({ stream: () => this.api.audiences() });
  protected readonly selection = signal<string | null>(null);
  protected readonly selected = computed(() =>
    this.audiences.hasValue()
      ? this.audiences.value().find(({ id }) => id === this.selection())
      : undefined,
  );
  protected readonly form = inject(NonNullableFormBuilder).group({
    nameAz: ['', [Validators.required, Validators.maxLength(100)]],
    nameEn: ['', [Validators.required, Validators.maxLength(100)]],
    taglineAz: ['', Validators.maxLength(200)],
    taglineEn: ['', Validators.maxLength(200)],
  });

  constructor() {
    effect(() => {
      const item = this.selected();
      if (item && !this.form.dirty) this.fill(item);
    });
  }

  protected open(item: AdminAudience) {
    if (item.id === this.selection() || !this.canLeave()) return;
    this.operation.reset();
    this.selection.set(item.id);
    this.fill(item);
  }

  canLeave() {
    return (
      !this.operation.busy() && (!this.form.dirty || this.operation.confirm('admin.editor.discard'))
    );
  }

  protected save() {
    const item = this.selected();
    if (!item) return;
    const model = this.form.getRawValue();
    const nameAz = model.nameAz.trim();
    const nameEn = model.nameEn.trim();
    if (this.form.invalid || !nameAz || !nameEn) {
      this.operation.invalid('admin.management.bothNames');
      return;
    }
    this.operation.run(
      this.api.saveAudience(item.id, {
        nameAz,
        nameEn,
        taglineAz: model.taglineAz.trim() || null,
        taglineEn: model.taglineEn.trim() || null,
      }),
      () => {
        this.form.markAsPristine();
        this.audiences.reload();
      },
    );
  }

  private fill(item: AdminAudience) {
    this.form.reset({
      nameAz: item.nameAz,
      nameEn: item.nameEn,
      taglineAz: item.taglineAz ?? '',
      taglineEn: item.taglineEn ?? '',
    });
  }
}
