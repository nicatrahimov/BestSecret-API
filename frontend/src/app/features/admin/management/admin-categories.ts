import {
  ChangeDetectionStrategy,
  Component,
  Injector,
  computed,
  effect,
  inject,
  signal,
} from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { TranslocoPipe } from '@jsverse/transloco';
import { AdminApi, AdminCategory } from '../admin-api';
import { AdminLanguage } from '../admin-language';
import { CategoryDraft } from '../management-models';
import { restoreReorderFocus } from '../reorder-focus';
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
  templateUrl: './admin-categories.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AdminCategories {
  private readonly api = inject(AdminApi);
  private readonly injector = inject(Injector);
  private readonly reorderButton = signal<HTMLButtonElement | null>(null);
  protected readonly language = inject(AdminLanguage);
  protected readonly operation = inject(AdminOperation);
  protected readonly categories = rxResource({ stream: () => this.api.categories() });
  protected readonly selection = signal<string | 'new' | null>(null);
  protected readonly rows = computed(() => {
    if (!this.categories.hasValue()) return [];
    const roots = this.categories.value();
    return roots.flatMap((root, index) => [
      { item: root, siblings: roots, index },
      ...root.children.map((item, index) => ({ item, siblings: root.children, index })),
    ]);
  });
  protected readonly selected = computed(
    () => this.rows().find(({ item }) => item.id === this.selection())?.item,
  );
  protected readonly form = inject(NonNullableFormBuilder).group({
    nameAz: ['', [Validators.required, Validators.maxLength(100)]],
    nameEn: ['', [Validators.required, Validators.maxLength(100)]],
    slugAz: ['', Validators.maxLength(80)],
    slugEn: ['', Validators.maxLength(80)],
    parentId: '',
    isActive: true,
  });

  constructor() {
    effect(() => {
      const item = this.selected();
      if (item && !this.form.dirty) this.fill(item);
    });
    effect(() => {
      const button = this.reorderButton();
      if (!button || this.operation.busy() || this.categories.isLoading()) return;
      this.reorderButton.set(null);
      restoreReorderFocus(button, this.injector);
    });
  }

  protected open(item?: AdminCategory, parentId = '') {
    if (this.operation.busy() || !this.canLeave()) return;
    this.operation.reset();
    this.selection.set(item?.id ?? 'new');
    this.fill(item, parentId);
  }

  protected close() {
    if (!this.canLeave()) return;
    this.selection.set(null);
    this.operation.reset();
    this.form.markAsPristine();
  }

  canLeave(): boolean {
    return (
      !this.operation.busy() && (!this.form.dirty || this.operation.confirm('admin.editor.discard'))
    );
  }

  protected save() {
    const value = this.form.getRawValue();
    const id = this.selection();
    if (!id || this.form.invalid || !value.nameAz.trim() || !value.nameEn.trim()) {
      this.operation.invalid('admin.management.bothNames');
      return;
    }
    const slugPattern = /^[a-z0-9]+(-[a-z0-9]+)*$/;
    if (
      id !== 'new' &&
      (!slugPattern.test(value.slugAz.trim()) || !slugPattern.test(value.slugEn.trim()))
    ) {
      this.operation.invalid('admin.editor.slugRule');
      return;
    }
    const draft: CategoryDraft = {
      ...value,
      parentId: value.parentId || null,
      nameAz: value.nameAz.trim(),
      nameEn: value.nameEn.trim(),
      slugAz: value.slugAz.trim(),
      slugEn: value.slugEn.trim(),
    };
    this.operation.run(this.api.saveCategory(id === 'new' ? null : id, draft), (created) => {
      this.form.markAsPristine();
      if (created) this.selection.set(created.id);
      this.categories.reload();
    });
  }

  protected move(
    item: AdminCategory,
    siblings: AdminCategory[],
    index: number,
    offset: number,
    event: MouseEvent,
  ) {
    const destination = index + offset;
    if (
      destination < 0 ||
      destination >= siblings.length ||
      this.categories.isLoading() ||
      this.operation.busy()
    )
      return;
    const ids = siblings.map(({ id }) => id);
    ids.splice(index, 1);
    ids.splice(destination, 0, item.id);
    if (event.detail === 0) this.reorderButton.set(event.currentTarget as HTMLButtonElement);
    this.operation.run(this.api.reorderCategories(item.parentId, ids), () =>
      this.categories.reload(),
    );
  }

  protected remove(item: AdminCategory) {
    if (
      this.operation.busy() ||
      !this.operation.confirm('admin.management.deleteCategory', this.language.name(item))
    )
      return;
    this.operation.run(
      this.api.deleteCategoryOrBanner('categories', item.id),
      () => {
        if (this.selection() === item.id) {
          this.selection.set(null);
          this.form.markAsPristine();
        }
        this.categories.reload();
      },
      'admin.management.deleted',
    );
  }

  private fill(item?: AdminCategory, parentId = '') {
    this.form.reset({
      nameAz: item?.nameAz ?? '',
      nameEn: item?.nameEn ?? '',
      slugAz: item?.slugAz ?? '',
      slugEn: item?.slugEn ?? '',
      parentId: item?.parentId ?? parentId,
      isActive: item?.isActive ?? true,
    });
  }
}
