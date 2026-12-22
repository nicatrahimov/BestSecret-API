import {
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  ElementRef,
  inject,
  input,
  linkedSignal,
  signal,
  viewChild,
} from '@angular/core';
import { DOCUMENT } from '@angular/common';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { TranslocoPipe, TranslocoService } from '@jsverse/transloco';
import { debounceTime, map, of, startWith, Subject, switchMap } from 'rxjs';
import {
  catalogPath,
  catalogPagePath,
  CatalogQuery,
  hasCatalogFilters,
  homePath,
  Language,
  otherLanguage,
  readCatalogQuery,
  writeCatalogQuery,
} from '../../../core/catalog-query';
import {
  CatalogProduct,
  Category,
  imagePath,
  localizedName,
  localizedPath,
  localizedSlug,
  ProductDetails,
  StorefrontApi,
  StorefrontData,
} from '../../../core/storefront-api';
import { homeAlternates, StorefrontSeo } from '../../../core/storefront-seo';
import { StoreHeader } from '../shared/store-header';
import { NotFound } from '../not-found/not-found';

@Component({
  imports: [RouterLink, TranslocoPipe, StoreHeader, NotFound],
  templateUrl: './storefront.html',
  styleUrls: ['./hero.scss', './storefront.scss', './collections.scss'],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class Storefront {
  readonly language = input.required<Language>();
  readonly catalogOnly = input.required<boolean>();
  readonly content = input.required<StorefrontData>();

  protected readonly homePath = homePath;
  protected readonly catalogPath = catalogPath;
  protected readonly imagePath = imagePath;
  protected readonly localizedName = localizedName;
  protected readonly localizedPath = localizedPath;
  protected readonly localizedSlug = localizedSlug;

  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly api = inject(StorefrontApi);
  private readonly seo = inject(StorefrontSeo);
  private readonly transloco = inject(TranslocoService);
  private readonly document = inject(DOCUMENT);
  private readonly params = toSignal(this.route.queryParamMap, { requireSync: true });
  private readonly searchChanges = new Subject<string>();
  private readonly detailRequests = new Subject<CatalogProduct | null>();
  private readonly detailDialog = viewChild.required<ElementRef<HTMLDialogElement>>('detailDialog');

  protected readonly query = computed(() => readCatalogQuery(this.params(), this.language()));
  protected readonly searchTerm = linkedSignal(() => this.query().term);
  protected readonly loading = computed(() => this.router.currentNavigation() !== null);
  protected readonly selectedAudience = computed(() => {
    const value = this.query().audience.toLowerCase();
    return (
      this.content().audiences?.find(
        (item) => item.code === value || item.slugAz === value || item.slugEn === value,
      )?.code ?? ''
    );
  });
  protected readonly alternateLanguage = computed(() => otherLanguage(this.language()));
  protected readonly collection = computed(() => {
    const state = this.content().collection;
    return state?.status === 'ready' ? state.collection : null;
  });
  protected readonly collectionProblem = computed(() => {
    const state = this.content().collection;
    return state && state.status !== 'ready' ? state.status : null;
  });
  protected readonly alternatePath = computed(() => {
    const collection = this.collection();
    if (collection)
      return localizedPath(collection.kind, collection.item, this.alternateLanguage());
    return this.catalogOnly()
      ? catalogPath(this.alternateLanguage())
      : homePath(this.alternateLanguage());
  });
  protected readonly discovery = computed(
    () => !this.catalogOnly() && !hasCatalogFilters(this.query()) && this.query().page === 1,
  );
  protected readonly audienceArt: Record<string, string> = {
    men: '/images/poc-men.webp',
    women: '/images/poc-women.webp',
    kids: '/images/poc-kids.webp',
  };
  protected readonly alternateParams = computed(() => {
    const group = this.categoryGroup();
    const active =
      group &&
      [group, ...group.children].find(
        (item) => localizedSlug(item, this.language()) === this.query().category,
      );
    const alternate = this.alternateLanguage();
    return writeCatalogQuery(
      { ...this.query(), category: active ? localizedSlug(active, alternate) : '' },
      alternate,
    );
  });
  protected readonly banner = computed(() => this.content().banners?.[0]);
  protected readonly spotlight = computed(() => {
    if (!this.discovery()) return undefined;
    return this.content().products?.items.find((item) => item.isBestSeller);
  });
  protected readonly categoryGroup = computed(() => {
    const matches = (category: Category) =>
      localizedSlug(category, this.language()) === this.query().category;
    return this.content().categories?.find(
      (category) => matches(category) || category.children.some(matches),
    );
  });
  protected readonly pageCount = computed(() => {
    const products = this.content().products;
    return products ? Math.max(1, Math.ceil(products.totalCount / products.pageSize)) : 1;
  });
  protected readonly priceFormat = computed(
    () =>
      new Intl.NumberFormat(this.language() === 'en' ? 'en-AZ' : 'az-AZ', {
        style: 'currency',
        currency: this.content().settings?.currencyCode ?? 'AZN',
        currencyDisplay: 'code',
      }),
  );
  protected readonly detail = signal<{
    selected: CatalogProduct;
    product: ProductDetails | null;
    pending: boolean;
  } | null>(null);

  constructor() {
    this.searchChanges.pipe(debounceTime(280), takeUntilDestroyed()).subscribe((term) => {
      if (term === this.searchTerm()) this.navigate({ term, page: 1 }, true);
    });
    this.detailRequests
      .pipe(
        switchMap((selected) => {
          if (!selected) return of(null);
          return this.api.product(localizedSlug(selected, this.language())).pipe(
            map((product) => ({ selected, product, pending: false })),
            startWith({ selected, product: null, pending: true }),
          );
        }),
        takeUntilDestroyed(),
      )
      .subscribe((value) => this.detail.set(value));

    effect(() => {
      if (this.collectionProblem()) return;
      const language = this.language();
      const query = this.query();
      const collection = this.collection();
      const products = this.content().products;
      const index =
        !hasCatalogFilters(query) &&
        !!products &&
        (!this.catalogOnly() || products.items.length > 0) &&
        query.page <= this.pageCount();
      const page = index ? query.page : 1;
      if (collection) {
        const title = localizedName(collection.item, language);
        const tagline =
          collection.kind === 'audience'
            ? language === 'en'
              ? collection.item.taglineEn
              : collection.item.taglineAz
            : null;
        this.seo.update(
          language,
          title + ' | Best Secret',
          tagline ?? title,
          {
            az: catalogPagePath(localizedPath(collection.kind, collection.item, 'az'), page),
            en: catalogPagePath(localizedPath(collection.kind, collection.item, 'en'), page),
          },
          index,
          {
            image: collection.item.imageKey ? imagePath(collection.item.imageKey) : undefined,
          },
        );
        return;
      }
      const heading = this.transloco.translate(
        this.catalogOnly() ? 'seo.catalog' : 'seo.title',
        {},
        language,
      );
      const description = this.transloco.translate('seo.description', {}, language);
      const paths = this.catalogOnly()
        ? { az: catalogPath('az'), en: catalogPath('en') }
        : homeAlternates;
      this.seo.update(
        language,
        heading,
        description,
        {
          az: catalogPagePath(paths.az, page),
          en: catalogPagePath(paths.en, page),
        },
        index,
      );
    });
  }

  protected search(value: string) {
    this.searchTerm.set(value);
    this.searchChanges.next(value);
  }

  protected submit(event: Event) {
    event.preventDefault();
    this.navigate({ term: this.searchTerm(), page: 1 });
  }

  protected clearSearch() {
    this.searchTerm.set('');
    this.navigate({ term: '', page: 1 });
  }

  protected changeSort(value: string) {
    const sort =
      value === 'name' || value === 'priceAsc' || value === 'priceDesc' || value === 'discount'
        ? value
        : 'recommended';
    this.navigate({ sort, page: 1 });
  }

  protected resetFilters() {
    this.searchTerm.set('');
    this.navigate({
      term: '',
      category: '',
      audience: '',
      onSale: false,
      page: 1,
      sort: 'recommended',
    });
  }

  protected pageParams(page: number) {
    return writeCatalogQuery({ ...this.query(), page }, this.language());
  }

  protected navigate(patch: Partial<CatalogQuery>, replaceUrl = false) {
    const query = { ...this.query(), term: this.searchTerm(), ...patch };
    void this.router.navigate([], {
      relativeTo: this.route,
      queryParams: writeCatalogQuery(query, this.language()),
      preserveFragment: true,
      replaceUrl,
    });
  }

  protected retry() {
    // Reloading keeps the bookmarked filters and lets SSR retry every failed request.
    this.document.location.reload();
  }

  protected openDetails(product: CatalogProduct) {
    this.detailRequests.next(product);
    this.detailDialog().nativeElement.showModal();
  }

  protected closeDetails() {
    this.detailDialog().nativeElement.close();
  }

  protected resetDetails() {
    this.detailRequests.next(null);
  }
}
