import {
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  inject,
  signal,
} from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { NonNullableFormBuilder, ReactiveFormsModule } from '@angular/forms';
import { TranslocoPipe } from '@jsverse/transloco';
import { AdminApi } from '../admin-api';
import { AdminLanguage } from '../admin-language';
import { AdminBanner } from '../management-models';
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
  templateUrl: './admin-banners.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AdminBanners {
  private readonly api = inject(AdminApi);
  private readonly language = inject(AdminLanguage);
  protected readonly operation = inject(AdminOperation);
  protected readonly banners = rxResource({ stream: () => this.api.banners() });
  protected readonly selection = signal<string | 'new' | null>(null);
  protected readonly selected = computed(() =>
    this.banners.hasValue()
      ? this.banners.value().find(({ id }) => id === this.selection())
      : undefined,
  );
  protected readonly form = inject(NonNullableFormBuilder).group({
    titleAz: '',
    titleEn: '',
    subtitleAz: '',
    subtitleEn: '',
    buttonTextAz: '',
    buttonTextEn: '',
    linkUrl: '',
    isActive: false,
    sortOrder: 0,
  });

  constructor() {
    effect(() => {
      const item = this.selected();
      if (item && !this.form.dirty) this.fill(item);
    });
  }

  protected title(item: AdminBanner) {
    return this.language.active() === 'en'
      ? item.titleEn || item.titleAz
      : item.titleAz || item.titleEn;
  }

  protected open(item?: AdminBanner) {
    if (!this.canLeave()) return;
    this.operation.reset();
    this.selection.set(item?.id ?? 'new');
    this.fill(item);
  }

  protected close() {
    if (!this.canLeave()) return;
    this.selection.set(null);
    this.form.markAsPristine();
    this.operation.reset();
  }

  canLeave() {
    return (
      !this.operation.busy() && (!this.form.dirty || this.operation.confirm('admin.editor.discard'))
    );
  }

  protected save() {
    const id = this.selection();
    if (!id) return;
    const value = this.form.getRawValue();
    const order = value.sortOrder ?? 0;
    if (!Number.isInteger(order) || order < -2147483648 || order > 2147483647) {
      this.operation.invalid('admin.management.integerOrder');
      return;
    }
    const text = (value: string) => value.trim() || null;
    this.operation.run(
      this.api.saveBanner(id === 'new' ? null : id, {
        isActive: value.isActive,
        sortOrder: order,
        linkUrl: text(value.linkUrl),
        titleAz: text(value.titleAz),
        titleEn: text(value.titleEn),
        subtitleAz: text(value.subtitleAz),
        subtitleEn: text(value.subtitleEn),
        buttonTextAz: text(value.buttonTextAz),
        buttonTextEn: text(value.buttonTextEn),
      }),
      (created) => {
        this.form.markAsPristine();
        if (created) this.selection.set(created.id);
        this.banners.reload();
      },
    );
  }

  protected remove(item: AdminBanner) {
    if (
      this.operation.busy() ||
      !this.operation.confirm('admin.management.deleteBanner', this.title(item) ?? '')
    )
      return;
    this.operation.run(
      this.api.deleteCategoryOrBanner('banners', item.id),
      () => {
        if (this.selection() === item.id) {
          this.selection.set(null);
          this.form.markAsPristine();
        }
        this.banners.reload();
      },
      'admin.management.deleted',
    );
  }

  private fill(item?: AdminBanner) {
    this.form.reset({
      titleAz: item?.titleAz ?? '',
      titleEn: item?.titleEn ?? '',
      subtitleAz: item?.subtitleAz ?? '',
      subtitleEn: item?.subtitleEn ?? '',
      buttonTextAz: item?.buttonTextAz ?? '',
      buttonTextEn: item?.buttonTextEn ?? '',
      linkUrl: item?.linkUrl ?? '',
      isActive: item?.isActive ?? false,
      sortOrder: item?.sortOrder ?? 0,
    });
  }
}
