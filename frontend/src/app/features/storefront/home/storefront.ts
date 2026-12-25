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
import { toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { TranslocoPipe, TranslocoService } from '@jsverse/transloco';
import { of, startWith, Subject, switchMap, timer } from 'rxjs';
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
  StorefrontApi,
  StorefrontData,
} from '../../../core/storefront-api';
import { formatCartMoney } from '../../../core/cart/whatsapp-order';
import { homeAlternates, StorefrontSeo } from '../../../core/storefront-seo';
import { categoryArt, categoryThumbnail } from '../shared/category-art';
import { ProductCard } from '../shared/product-card';
import { StoreFooter } from '../shared/store-footer';
import { StoreHeader } from '../shared/store-header';
import { NotFound } from '../not-found/not-found';

@Component({
  imports: [
    NgTemplateOutlet,
    RouterLink,
    TranslocoPipe,
    StoreHeader,
    StoreFooter,
    ProductCard,
    NotFound,
  ],
  templateUrl: './storefront.html',
  styleUrls: [
    './hero.scss',
    './storefront.scss',
    './collections.scss',
    './catalog-bar.scss',
    './suggestions.scss',
  ],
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
  protected readonly categoryThumbnail = categoryThumbnail;

  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly seo = inject(StorefrontSeo);
  private readonly transloco = inject(TranslocoService);
  private readonly document = inject(DOCUMENT);
  private readonly params = toSignal(this.route.queryParamMap, { requireSync: true });
  private readonly api = inject(StorefrontApi);
  private readonly searchChanges = new Subject<string>();
  protected readonly suggestionsOpen = signal(false);
  protected readonly activeIndex = signal(-1);
  protected readonly suggestions = toSignal(
    this.searchChanges.pipe(
      switchMap((term) => {
        if (!term) return of(undefined);
        const collection = this.collection();
        const scope = collection
          ? { kind: collection.kind, slug: localizedSlug(collection.item, this.language()) }
          : undefined;
        return timer(180).pipe(
          switchMap(() =>
            this.api.catalogPage({ ...this.query(), term, page: 1 }, this.language(), scope, 6),
          ),
          startWith(undefined),
        );
      }),
    ),
  );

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
    return categoryArt(group.parent?.slugEn ?? group.item.slugEn);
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
  private readonly filteredCategory = computed(() => {
    const group = this.categoryGroup();
    return (
      group &&
      [group, ...group.children].find(
        (item) => localizedSlug(item, this.language()) === this.query().category,
      )
    );
  });
  protected readonly currentCategory = computed(() => {
    const collection = this.collection();
    return (collection?.kind === 'category' ? collection.item : this.filteredCategory())?.id;
  });
  protected readonly alternateParams = computed(() => {
    const active = this.filteredCategory();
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
  protected readonly currency = computed(() => this.content().settings?.currencyCode ?? 'AZN');
  constructor() {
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
  protected money(value: number) {
    return formatCartMoney(value, this.language(), this.currency());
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
    this.activeIndex.set(-1);
    this.suggestionsOpen.set(!!value.trim());
    this.searchChanges.next(value.trim());
  }

  protected closeSuggestions() {
    if (!this.suggestionsOpen()) return;
    this.suggestionsOpen.set(false);
    this.activeIndex.set(-1);
    this.searchChanges.next('');
  }

  protected leaveSearch(event: FocusEvent) {
    if (!(event.currentTarget as HTMLElement).contains(event.relatedTarget as Node | null))
      this.closeSuggestions();
  }

  protected searchKey(event: KeyboardEvent) {
    if (event.isComposing) return;
    if (event.key === 'Escape' && this.suggestionsOpen()) {
      event.preventDefault();
      this.closeSuggestions();
      return;
    }
    if (event.key !== 'ArrowDown' && event.key !== 'ArrowUp') return;
    if (!this.searchTerm().trim()) return;
    event.preventDefault();
    if (!this.suggestionsOpen()) this.search(this.searchTerm());
    const count = this.suggestions()?.items.length ?? 0;
    if (!count) return;
    const current = this.activeIndex();
    const index =
      event.key === 'ArrowDown' ? (current + 1) % count : current <= 0 ? count - 1 : current - 1;
    this.activeIndex.set(index);
    this.document
      .getElementById('suggestion-' + index)
      ?.scrollIntoView({ block: 'nearest', behavior: 'instant' });
  }

  protected submit(event: Event) {
    event.preventDefault();
    const selected = this.suggestions()?.items[this.activeIndex()];
    this.closeSuggestions();
    if (selected) {
      void this.router.navigateByUrl(localizedPath('product', selected, this.language()));
      return;
    }
    void this.navigate({ term: this.searchTerm().trim(), page: 1 }).then(() => this.showResults());
  }

  protected clearSearch() {
    this.closeSuggestions();
    this.searchTerm.set('');
    if (this.query().term) this.navigate({ term: '', page: 1 });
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

  protected navigate(patch: Partial<CatalogQuery>) {
    this.closeSuggestions();
    const query = { ...this.query(), ...patch };
    return this.router.navigate([], {
      relativeTo: this.route,
      queryParams: writeCatalogQuery(query, this.language()),
      preserveFragment: true,
    });
  }

  protected retry() {
    // Reloading keeps the bookmarked filters and lets SSR retry every failed request.
    this.document.location.reload();
  }
}
