import { DOCUMENT } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  HostListener,
  Injector,
  afterNextRender,
  computed,
  effect,
  inject,
  signal,
  viewChild,
} from '@angular/core';
import { rxResource, takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import {
  FormControl,
  NonNullableFormBuilder,
  ReactiveFormsModule,
  Validators,
} from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { TranslocoPipe, TranslocoService } from '@jsverse/transloco';
import { finalize, forkJoin, of, switchMap, tap } from 'rxjs';
import {
  AdminApi,
  AdminProductDetails,
  AdminProductInput,
  AdminVariantInput,
  productFlags,
} from '../admin-api';
import { AdminLanguage } from '../admin-language';
import { ProductImagesEditor } from './product-images-editor';
import { adminProblem } from '../admin-problem';
import { restoreReorderFocus } from '../reorder-focus';
import { priceError, discountPercent } from './product-editor-validation';

@Component({
  imports: [ReactiveFormsModule, RouterLink, TranslocoPipe, ProductImagesEditor],
  templateUrl: './product-editor.html',
  styleUrl: './product-editor.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ProductEditor {
  private readonly api = inject(AdminApi);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);
  private readonly document = inject(DOCUMENT);
  private readonly injector = inject(Injector);
  private readonly translations = inject(TranslocoService);
  private readonly fb = inject(NonNullableFormBuilder);
  private readonly params = toSignal(this.route.paramMap, { requireSync: true });
  protected readonly createdId = signal<string | null>(null);
  private readonly imageEditor = viewChild(ProductImagesEditor);
  protected readonly language = inject(AdminLanguage);
  protected readonly flags = productFlags;
  protected readonly discount = discountPercent;
  protected readonly activeId = computed(() => this.params().get('id') ?? 'new');
  protected readonly saving = signal(false);
  protected readonly submitted = signal(false);
  protected readonly saved = signal(false);
  protected readonly requiresRefresh = signal(false);
  protected readonly errors = signal<string[] | null>(null);
  protected readonly invalidMessage = signal('');
  protected readonly form = this.fb.group({
    brand: ['', [Validators.required, Validators.maxLength(100)]],
    nameAz: ['', Validators.maxLength(200)],
    nameEn: ['', Validators.maxLength(200)],
    slugAz: ['', [Validators.maxLength(80), Validators.pattern(/^[a-z0-9]+(-[a-z0-9]+)*$/)]],
    slugEn: ['', [Validators.maxLength(80), Validators.pattern(/^[a-z0-9]+(-[a-z0-9]+)*$/)]],
    descriptionAz: ['', Validators.maxLength(5000)],
    descriptionEn: ['', Validators.maxLength(5000)],
    sortOrder: this.fb.control(0, [Validators.min(-2147483648), Validators.max(2147483647)]),
    externalRef: this.fb.control<string | null>(null),
    categoryIds: this.fb.control<string[]>([]),
    audienceIds: this.fb.control<string[]>([]),
    isActive: false,
    isFeatured: false,
    isBestSeller: false,
    isNew: false,
    variants: this.fb.array([this.variant(undefined, true)]),
  });
  protected readonly variants = this.form.controls.variants;
  protected readonly model = rxResource({
    params: () => this.activeId(),
    stream: ({ params: id }) =>
      forkJoin({
        categories: this.api.categories(),
        audiences: this.api.audiences(),
        product: id === 'new' ? of(null) : this.api.product(id),
      }),
  });

  constructor() {
    effect(() => {
      if (!this.model.hasValue() || this.model.isLoading()) return;
      this.loadForm(this.model.value().product);
      this.errors.set(null);
      this.invalidMessage.set('');
      this.requiresRefresh.set(false);
      this.submitted.set(false);
      if (this.model.value().product && this.route.snapshot.fragment === 'product-images') {
        afterNextRender(() => this.document.getElementById('product-images')?.focus(), {
          injector: this.injector,
        });
      }
    });
  }

  canLeave() {
    if (this.saving() || this.imageEditor()?.busy()) return false;
    return (
      !this.hasUnsavedChanges() ||
      window.confirm(this.translations.translate('admin.editor.discard'))
    );
  }

  @HostListener('window:beforeunload', ['$event'])
  protected beforeUnload(event: BeforeUnloadEvent) {
    if (this.hasUnsavedChanges() || this.saving() || this.imageEditor()?.busy())
      event.preventDefault();
  }

  protected toggleAssignment(field: 'categoryIds' | 'audienceIds', id: string, selected: boolean) {
    const control = this.form.controls[field];
    control.setValue(
      selected ? [...control.value, id] : control.value.filter((item) => item !== id),
    );
    control.markAsDirty();
  }

  protected addVariant() {
    if (this.variants.length >= 50) return;
    this.variants.push(this.variant());
    this.variants.markAsDirty();
  }

  protected removeVariant(index: number) {
    if (this.variants.length <= 1) return;
    if (!window.confirm(this.translations.translate('admin.editor.removeVariantConfirm'))) return;
    const wasDefault = this.variants.at(index).controls.isDefault.value;
    this.variants.removeAt(index);
    if (wasDefault) this.setDefault(0);
    this.variants.markAsDirty();
  }

  protected setDefault(index: number) {
    this.variants.controls.forEach((variant, position) =>
      variant.controls.isDefault.setValue(index === position),
    );
    this.variants.markAsDirty();
  }

  protected moveVariant(index: number, step: number, event: MouseEvent) {
    const destination = index + step;
    if (destination < 0 || destination >= this.variants.length) return;
    const row = this.variants.at(index);
    this.variants.removeAt(index);
    this.variants.insert(destination, row);
    this.variants.markAsDirty();
    if (event.detail === 0)
      restoreReorderFocus(event.currentTarget as HTMLButtonElement, this.injector);
  }

  protected save() {
    if (this.saving() || this.requiresRefresh() || this.createdId()) return;
    this.submitted.set(true);
    this.saved.set(false);
    this.errors.set(null);
    this.form.markAllAsTouched();
    const value = this.form.getRawValue();
    const nameAz = value.nameAz.trim();
    const nameEn = value.nameEn.trim();
    const invalid =
      !value.brand.trim() || (!nameAz && !nameEn)
        ? 'required'
        : value.isActive &&
            (!nameAz || !nameEn || !value.categoryIds.length || !value.audienceIds.length)
          ? 'activeRequirements'
          : this.form.invalid || !Number.isInteger(value.sortOrder ?? 0)
            ? 'invalidFields'
            : '';
    this.invalidMessage.set(invalid);
    if (invalid) return;

    const text = (value: string) => value.trim() || null;
    const payload: AdminProductInput = {
      ...value,
      nameAz,
      nameEn,
      brand: value.brand.trim(),
      slugAz: text(value.slugAz),
      slugEn: text(value.slugEn),
      descriptionAz: text(value.descriptionAz),
      descriptionEn: text(value.descriptionEn),
      sortOrder: value.sortOrder ?? 0,
      variants: value.variants.map((variant) => ({
        ...variant,
        price: variant.price ?? 0,
        volume: text(variant.volume),
        colorAz: text(variant.colorAz),
        colorEn: text(variant.colorEn),
        colorCode: text(variant.colorCode),
        colorHex: text(variant.colorHex),
      })),
    };
    this.saving.set(true);
    const id = this.activeId();
    if (id === 'new') {
      this.api
        .createProduct(payload)
        .pipe(
          takeUntilDestroyed(this.destroyRef),
          finalize(() => this.saving.set(false)),
        )
        .subscribe({
          next: ({ id }) => {
            this.createdId.set(id);
            this.form.markAsPristine();
            this.saving.set(false);
            this.saved.set(true);
            void this.router.navigate(['/admin/products', id], {
              replaceUrl: true,
              fragment: 'product-images',
            });
          },
          error: (error: unknown) => this.errors.set(adminProblem(error)),
        });
      return;
    }
    this.api
      .updateProduct(id, payload)
      .pipe(
        tap(() => {
          this.form.markAsPristine();
          this.saved.set(true);
          this.requiresRefresh.set(true);
        }),
        switchMap(() => this.api.product(id)),
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.saving.set(false)),
      )
      .subscribe({
        next: (product) => {
          // A save can assign slugs and variant IDs. Use the server's version for subsequent saves.
          this.loadForm(product);
          this.requiresRefresh.set(false);
        },
        error: (error: unknown) => {
          if (!this.requiresRefresh()) this.errors.set(adminProblem(error));
        },
      });
  }

  protected refreshSavedProduct() {
    if (this.saving()) return;
    this.errors.set(null);
    this.saving.set(true);
    this.api
      .product(this.activeId())
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.saving.set(false)),
      )
      .subscribe({
        next: (product) => {
          this.loadForm(product);
          this.requiresRefresh.set(false);
        },
        error: (error: unknown) => this.errors.set(adminProblem(error)),
      });
  }

  private hasUnsavedChanges() {
    return this.form.dirty || !!this.imageEditor()?.hasChanges();
  }

  private loadForm(product: AdminProductDetails | null) {
    this.variants.clear();
    if (product?.variants.length) {
      product.variants.forEach((variant) => this.variants.push(this.variant(variant)));
    } else {
      this.variants.push(this.variant(undefined, true));
    }
    this.form.reset({
      brand: product?.brand ?? '',
      nameAz: product?.nameAz ?? '',
      nameEn: product?.nameEn ?? '',
      slugAz: product?.slugAz ?? '',
      slugEn: product?.slugEn ?? '',
      descriptionAz: product?.descriptionAz ?? '',
      descriptionEn: product?.descriptionEn ?? '',
      externalRef: product?.externalRef ?? null,
      sortOrder: product?.sortOrder ?? 0,
      categoryIds: product?.categoryIds ?? [],
      audienceIds: product?.audienceIds ?? [],
      isActive: product?.isActive ?? false,
      isFeatured: product?.isFeatured ?? false,
      isBestSeller: product?.isBestSeller ?? false,
      isNew: product?.isNew ?? false,
      variants: this.variants.getRawValue(),
    });
    if (this.activeId() !== 'new') this.createdId.set(null);
  }

  private variant(value?: AdminVariantInput, isDefault = false) {
    return this.fb.group(
      {
        id: this.fb.control<string | null>(value?.id ?? null),
        volume: [value?.volume ?? '', Validators.maxLength(100)],
        colorAz: [value?.colorAz ?? '', Validators.maxLength(100)],
        colorEn: [value?.colorEn ?? '', Validators.maxLength(100)],
        colorCode: [value?.colorCode ?? '', Validators.maxLength(100)],
        colorHex: [value?.colorHex ?? '', Validators.pattern(/^#[0-9a-f]{6}$/i)],
        price: new FormControl<number | null>(value?.price ?? null),
        salePrice: new FormControl<number | null>(value?.salePrice ?? null),
        inStock: value?.inStock ?? true,
        isDefault: value?.isDefault ?? isDefault,
      },
      {
        validators: (group) => {
          const error = priceError(group.get('price')?.value, group.get('salePrice')?.value);
          return error ? { [error]: true } : null;
        },
      },
    );
  }
}
