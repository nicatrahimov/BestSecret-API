import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { DOCUMENT, Injectable, InjectionToken, inject } from '@angular/core';
import { catchError, forkJoin, map, Observable, of, switchMap } from 'rxjs';
import { CatalogQuery, Language, collectionPath, hasCatalogFilters } from './catalog-query';
import { CartLine, CartQuote } from './cart/cart-model';

export interface LocalizedName {
  nameAz: string;
  nameEn: string;
}

export interface LocalizedSlug {
  slugAz: string;
  slugEn: string;
}

export interface Category extends LocalizedName, LocalizedSlug {
  id: string;
  imageKey: string | null;
  productCount: number;
  children: Category[];
}

export interface Audience extends LocalizedName, LocalizedSlug {
  id: string;
  code: string;
  taglineAz: string | null;
  taglineEn: string | null;
  imageKey: string | null;
  productCount: number;
}

export interface CatalogProduct extends LocalizedName, LocalizedSlug {
  id: string;
  brand: string;
  imageKey: string | null;
  inStock: boolean;
  isBestSeller: boolean;
  isNew: boolean;
  variantCount: number;
  defaultVariant: ProductVariant;
}

export interface CatalogPage {
  items: CatalogProduct[];
  page: number;
  pageSize: number;
  totalCount: number;
}

export interface Banner {
  titleAz: string | null;
  titleEn: string | null;
  subtitleAz: string | null;
  subtitleEn: string | null;
  buttonTextAz: string | null;
  buttonTextEn: string | null;
  linkUrl: string | null;
  imageKey: string;
}

export interface StoreSettings {
  whatsappNumber: string;
  phoneDisplay: string | null;
  email: string | null;
  addressAz: string | null;
  addressEn: string | null;
  instagramUrl: string | null;
  facebookUrl: string | null;
  tiktokUrl: string | null;
  currencyCode: string;
}

export interface ProductVariant {
  id: string;
  volume: string | null;
  colorAz: string | null;
  colorEn: string | null;
  colorCode: string | null;
  colorHex: string | null;
  price: number;
  salePrice: number | null;
  discountPercent: number;
  inStock: boolean;
  isDefault: boolean;
}

export interface ProductImage {
  id: string;
  fileKey: string;
  altAz: string | null;
  altEn: string | null;
  width: number;
  height: number;
}

export interface ProductDetails extends LocalizedName, LocalizedSlug {
  brand: string;
  descriptionAz: string | null;
  descriptionEn: string | null;
  variants: ProductVariant[];
  images: ProductImage[];
  categories: (LocalizedName & LocalizedSlug & { id: string })[];
}

export type CollectionRoute = { kind: 'audience' | 'category'; slug: string };
export type Collection =
  { kind: 'audience'; item: Audience } | { kind: 'category'; item: Category; parent?: Category };
export type CollectionState =
  { status: 'ready'; collection: Collection } | { status: 'missing' | 'unavailable' };
export type ProductState =
  { status: 'ready'; product: ProductDetails } | { status: 'missing' | 'unavailable' };
export type Shelf = 'featured' | 'onSale' | 'bestSeller' | 'isNew';

export interface StoreDetails {
  settings: StoreSettings | null;
  categories: Category[] | null;
  audiences: Audience[] | null;
}

export interface ProductContent extends StoreDetails {
  state: ProductState;
  related: CatalogProduct[];
}

export interface StorefrontData extends StoreDetails {
  products: CatalogPage | null;
  banners: Banner[] | null;
  collection: CollectionState | null;
  shelves: { type: Shelf; items: CatalogProduct[] }[];
}

const RELATED_LIMIT = 4;

export const API_ORIGIN = new InjectionToken<string>('API origin', {
  factory: () => inject(DOCUMENT).location?.origin ?? '',
});

@Injectable({ providedIn: 'root' })
export class StorefrontApi {
  private readonly http = inject(HttpClient);
  private readonly origin = inject(API_ORIGIN);

  catalogPage(query: CatalogQuery, language: Language, scope?: CollectionRoute, pageSize = 12) {
    return this.get<CatalogPage>('products', {
      ...(query.term ? { q: query.term } : {}),
      ...(scope?.kind === 'audience'
        ? { audience: scope.slug }
        : query.audience
          ? { audience: query.audience }
          : {}),
      ...(scope?.kind === 'category'
        ? { category: scope.slug }
        : query.category
          ? { category: query.category }
          : {}),
      ...(query.onSale ? { onSale: 'true' } : {}),
      sort: query.sort,
      lang: language,
      page: query.page,
      pageSize,
    });
  }

  storefront(
    query: CatalogQuery,
    language: Language,
    catalogOnly: boolean,
    scope?: CollectionRoute,
  ): Observable<StorefrontData> {
    const showDiscovery = !catalogOnly && !hasCatalogFilters(query) && query.page === 1;
    return forkJoin({
      products: this.catalogPage(query, language, scope),
      categories: this.get<Category[]>('categories'),
      banners: catalogOnly ? of([]) : this.get<Banner[]>('banners'),
      settings: this.settings(),
      audiences: this.get<Audience[]>('audiences'),
      shelves: showDiscovery ? this.shelves(language) : of([]),
    }).pipe(
      map((content) => ({
        ...content,
        collection: scope ? findCollection(scope, content.categories, content.audiences) : null,
      })),
    );
  }

  product(slug: string) {
    return this.productPage(slug).pipe(
      map((state) => (state.status === 'ready' ? state.product : null)),
    );
  }

  productPage(slug: string): Observable<ProductState> {
    return this.http
      .get<ProductDetails>(this.url('products/by-slug/' + encodeURIComponent(slug)), {
        timeout: 4000,
      })
      .pipe(
        map((product): ProductState => ({ status: 'ready', product })),
        catchError((error: unknown) =>
          of<ProductState>({
            status:
              error instanceof HttpErrorResponse && error.status === 404
                ? 'missing'
                : 'unavailable',
          }),
        ),
      );
  }

  productContent(slug: string, language: Language): Observable<ProductContent> {
    return forkJoin({
      page: this.productPage(slug).pipe(
        switchMap((state) =>
          (state.status === 'ready' ? this.related(state.product, language) : of([])).pipe(
            map((related) => ({ state, related })),
          ),
        ),
      ),
      settings: this.settings(),
      categories: this.get<Category[]>('categories'),
      audiences: this.get<Audience[]>('audiences'),
    }).pipe(map(({ page, ...store }) => ({ ...page, ...store })));
  }

  settings() {
    return this.get<StoreSettings>('settings');
  }

  validateCart(lines: CartLine[]) {
    return this.http
      .post<CartQuote>(
        this.url('cart/validate'),
        { lines },
        { timeout: 4000, transferCache: false },
      )
      .pipe(catchError(() => of(null)));
  }

  private related(product: ProductDetails, language: Language): Observable<CatalogProduct[]> {
    const category = product.categories[0];
    if (!category) return of([]);
    // One extra item, because the category also contains the current product.
    return this.get<CatalogPage>('products', {
      category: localizedSlug(category, language),
      sort: 'recommended',
      lang: language,
      pageSize: RELATED_LIMIT + 1,
    }).pipe(map((page) => relatedProducts(product, page?.items ?? [])));
  }

  private shelves(language: Language) {
    const types: Shelf[] = ['featured', 'onSale', 'bestSeller', 'isNew'];
    return forkJoin(
      types.map((type) =>
        this.get<CatalogPage>('products', {
          [type]: 'true',
          lang: language,
          pageSize: 4,
          ...(type === 'onSale' ? { sort: 'discount' } : {}),
        }).pipe(map((page) => ({ type, items: page?.items ?? [] }))),
      ),
    ).pipe(map((shelves) => shelves.filter((shelf) => shelf.items.length)));
  }

  private get<T>(route: string, params: Record<string, string | number> = {}) {
    return this.http
      .get<T>(this.url(route), { params, timeout: 4000 })
      .pipe(catchError(() => of(null)));
  }

  private url(route: string) {
    return this.origin + '/api/v1/' + route;
  }
}

export const localizedName = (item: LocalizedName, language: Language) =>
  language === 'en' ? item.nameEn : item.nameAz;

export const localizedSlug = (item: LocalizedSlug, language: Language) =>
  language === 'en' ? item.slugEn : item.slugAz;

export const localizedPath = (
  kind: 'audience' | 'category' | 'product',
  item: LocalizedSlug,
  language: Language,
) => collectionPath(kind, language, localizedSlug(item, language));

export function relatedProducts(product: LocalizedSlug, items: CatalogProduct[]) {
  return items
    .filter((item) => item.inStock && item.slugAz !== product.slugAz)
    .slice(0, RELATED_LIMIT);
}

export function findCollection(
  scope: CollectionRoute,
  categories: Category[] | null,
  audiences: Audience[] | null,
): CollectionState {
  const matches = (item: LocalizedSlug) => item.slugAz === scope.slug || item.slugEn === scope.slug;
  if (scope.kind === 'audience') {
    if (!audiences) return { status: 'unavailable' };
    const item = audiences.find(matches);
    return item
      ? { status: 'ready', collection: { kind: 'audience', item } }
      : { status: 'missing' };
  }
  if (!categories) return { status: 'unavailable' };
  for (const parent of categories) {
    if (matches(parent)) return { status: 'ready', collection: { kind: 'category', item: parent } };
    const item = parent.children.find(matches);
    if (item) return { status: 'ready', collection: { kind: 'category', item, parent } };
  }
  return { status: 'missing' };
}

export function imagePath(key: string, size = 800): string {
  return '/images/' + key.split('/').map(encodeURIComponent).join('/') + '-' + size + '.webp';
}
