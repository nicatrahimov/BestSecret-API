import {
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  inject,
  input,
  linkedSignal,
  signal,
} from '@angular/core';
import { DOCUMENT, NgTemplateOutlet } from '@angular/common';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { TranslocoPipe, TranslocoService } from '@jsverse/transloco';
import { debounceTime, Subject } from 'rxjs';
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
  Category,
  imagePath,
  localizedName,
  localizedPath,
  localizedSlug,
  StorefrontData,
} from '../../../core/storefront-api';
import { homeAlternates, StorefrontSeo } from '../../../core/storefront-seo';
import { StoreHeader } from '../shared/store-header';
import { NotFound } from '../not-found/not-found';

@Component({
  imports: [NgTemplateOutlet, RouterLink, TranslocoPipe, StoreHeader, NotFound],
  templateUrl: './storefront.html',
  styleUrls: ['./hero.scss', './storefront.scss', './collections.scss', './catalog-bar.scss'],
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
  private readonly seo = inject(StorefrontSeo);
  private readonly transloco = inject(TranslocoService);
  private readonly document = inject(DOCUMENT);
  private readonly params = toSignal(this.route.queryParamMap, { requireSync: true });
  private readonly searchChanges = new Subject<string>();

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
  protected readonly collectionImage = computed(() => {
    const group = this.collection();
    if (!group) return '/atelier/light.webp';
    if (group.item.imageKey) return imagePath(group.item.imageKey, 800);
    if (group.kind === 'audience')
      return this.audienceArt[group.item.code] ?? '/atelier/light.webp';
    return this.categoryArt(group.parent?.slugEn ?? group.item.slugEn);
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

  private readonly photos = ['/atelier/amber.webp', '/atelier/pink.webp', '/atelier/noir.webp'];
  protected readonly slideCount = computed(
    () => this.content().banners?.length || this.photos.length,
  );
  protected readonly slideIndex = linkedSignal({
    source: this.slideCount,
    computation: (): number => 0,
  });
  protected readonly changed = signal(false);
  protected readonly banner = computed(() => this.content().banners?.[this.slideIndex()]);
  protected readonly slideImage = computed(() => {
    const banner = this.banner();
    return banner ? imagePath(banner.imageKey, 1600) : this.photos[this.slideIndex()];
  });
  protected readonly brands = computed(() =>
    [
      ...new Set(
        this.content()
          .products?.items.map((item) => item.brand)
          .filter(Boolean),
      ),
    ].slice(0, 3),
  );
  protected swipeStart = 0;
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
  constructor() {
    this.searchChanges.pipe(debounceTime(280), takeUntilDestroyed()).subscribe((term) => {
      if (term === this.searchTerm()) this.navigate({ term, page: 1 }, true);
    });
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
        this.catalogOnly() ? undefined : { image: '/atelier/amber.webp' },
      );
    });
  }

  protected readonly expanded = signal(false);
  private readonly artwork = [
    'perfumes',
    'makeup',
    'skincare',
    'hair-care',
    'gift-sets',
    'cosmetics',
    'body-care',
    'accessories',
  ];
  protected categoryArt(slug: string) {
    return '/atelier/' + (this.artwork.includes(slug) ? slug : 'light') + '.webp';
  }
  protected turn(step: number) {
    this.changed.set(true);
    this.slideIndex.update((i) => (i + step + this.slideCount()) % this.slideCount());
  }
  protected slideNumber(n: number) {
    return String(n).padStart(2, '0');
  }
  protected swipe(event: TouchEvent) {
    const dx = event.changedTouches[0].clientX - this.swipeStart;
    if (Math.abs(dx) > 50 && this.slideCount() > 1) this.turn(dx < 0 ? 1 : -1);
  }
  protected tilt(event: PointerEvent, portrait: HTMLElement) {
    if (
      event.pointerType !== 'mouse' ||
      this.document.defaultView?.matchMedia('(prefers-reduced-motion: reduce)').matches
    )
      return;
    const rect = (event.currentTarget as HTMLElement).getBoundingClientRect();
    portrait.style.setProperty('--x', ((event.clientX - rect.left) / rect.width - 0.5) * 4 + '%');
    portrait.style.setProperty('--y', ((event.clientY - rect.top) / rect.height - 0.5) * 4 + '%');
  }
  protected chooseCategory(category: Category) {
    const slug =
      this.categoryGroup()?.id === category.id ? '' : localizedSlug(category, this.language());
    void this.navigate({ category: slug, page: 1 }).then(() => this.showResults());
  }
  protected findBrand(brand: string) {
    this.searchTerm.set(brand);
    void this.navigate({ term: brand, page: 1 }).then(() => this.showResults());
  }
  private showResults() {
    const results = this.document.getElementById(
      this.query().category && !this.catalogOnly() ? 'categories' : 'results',
    );
    results?.focus({ preventScroll: true });
    results?.scrollIntoView();
  }
  protected search(value: string) {
    this.searchTerm.set(value);
    this.searchChanges.next(value);
  }

  protected submit(event: Event) {
    event.preventDefault();
    void this.navigate({ term: this.searchTerm(), page: 1 }).then(() => this.showResults());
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
    return this.router.navigate([], {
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
}
