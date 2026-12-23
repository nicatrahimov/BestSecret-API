import { CurrencyPipe } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  computed,
  effect,
  inject,
  signal,
} from '@angular/core';
import { rxResource, takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { NonNullableFormBuilder, ReactiveFormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { TranslocoPipe, TranslocoService } from '@jsverse/transloco';
import { Observable, finalize, forkJoin } from 'rxjs';
import { imagePath } from '../../core/storefront-api';
import {
  AdminApi,
  AdminProductFilters,
  AdminProductRow,
  ProductFlag,
  productFlags,
  productStatuses,
} from './admin-api';
import { AdminLanguage } from './admin-language';

@Component({
  imports: [CurrencyPipe, ReactiveFormsModule, RouterLink, TranslocoPipe],
  templateUrl: './admin-products.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AdminProducts {
  private readonly api = inject(AdminApi);
  private readonly translations = inject(TranslocoService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly filters = signal<AdminProductFilters>({
    q: '',
    status: 'all',
    categoryId: '',
    audience: '',
    page: 1,
  });

  protected readonly language = inject(AdminLanguage);
  protected readonly statuses = productStatuses;
  protected readonly flags = productFlags;
  protected readonly imagePath = imagePath;
  protected readonly saving = signal(false);
  protected readonly mutationFailed = signal(false);
  protected readonly form = inject(NonNullableFormBuilder).group({
    q: '',
    status: this.filters().status,
    categoryId: '',
    audience: '',
  });
  protected readonly options = rxResource({
    stream: () => forkJoin({ categories: this.api.categories(), audiences: this.api.audiences() }),
  });
  protected readonly products = rxResource({
    params: () => this.filters(),
    stream: ({ params }) => this.api.products(params),
  });
  protected readonly pageCount = computed(() => {
    if (!this.products.hasValue()) return 1;
    const page = this.products.value();
    return Math.max(1, Math.ceil(page.totalCount / page.pageSize));
  });

  constructor() {
    effect(() => {
      if (!this.products.hasValue()) return;
      const result = this.products.value();
      if (result.page > this.pageCount()) this.page(this.pageCount());
    });
  }

  protected search() {
    const input = this.form.getRawValue();
    this.filters.set({ ...input, q: input.q.trim(), page: 1 });
    this.mutationFailed.set(false);
  }

  protected page(number: number) {
    this.filters.update((filters) => ({ ...filters, page: number }));
    this.mutationFailed.set(false);
  }

  protected toggle(item: AdminProductRow, flag: ProductFlag) {
    this.save(this.api.setProductFlag(item.id, flag, !item[flag]));
  }

  protected remove(item: AdminProductRow) {
    if (this.saving()) return;
    const label = this.language.name(item) || item.brand;
    if (!window.confirm(this.translations.translate('admin.deleteConfirm', { name: label })))
      return;

    this.save(this.api.deleteProduct(item.id));
  }

  private save(request: Observable<void>) {
    if (this.saving()) return;
    this.mutationFailed.set(false);
    this.saving.set(true);
    request
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.saving.set(false)),
      )
      .subscribe({
        next: () => this.products.reload(),
        error: () => this.mutationFailed.set(true),
      });
  }
}
