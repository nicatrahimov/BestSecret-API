import { inject, RESPONSE_INIT } from '@angular/core';
import { ResolveFn, Route, Routes } from '@angular/router';
import { TranslocoService } from '@jsverse/transloco';
import { forkJoin, map, tap } from 'rxjs';
import { Language, readCatalogQuery } from './core/catalog-query';
import {
  CollectionRoute,
  ProductState,
  StorefrontApi,
  StorefrontData,
  StoreSettings,
} from './core/storefront-api';

function updateResponseStatus(response: ResponseInit | null, status: string | undefined) {
  if (response && status === 'missing') response.status = 404;
  if (response && status === 'unavailable') response.status = 503;
}

const loadLanguage: ResolveFn<Language> = (route) => {
  const language: Language = route.data['language'] === 'en' ? 'en' : 'az';
  const transloco = inject(TranslocoService);
  transloco.setActiveLang(language);
  return transloco.load(language).pipe(map(() => language));
};

const loadStorefront: ResolveFn<StorefrontData> = (route) => {
  const language: Language = route.data['language'] === 'en' ? 'en' : 'az';
  const kind = route.data['collectionKind'];
  const scope: CollectionRoute | undefined =
    kind === 'category' || kind === 'audience'
      ? { kind, slug: route.paramMap.get('slug') ?? route.url[0]?.path ?? '' }
      : undefined;
  const response = inject(RESPONSE_INIT);
  const query = readCatalogQuery(route.queryParamMap, language);
  return inject(StorefrontApi)
    .storefront(query, language, route.data['catalogOnly'] === true, scope)
    .pipe(
      tap((content) => {
        const status = content.collection?.status;
        if (status === 'missing' || status === 'unavailable')
          updateResponseStatus(response, status);
        else if (!content.products) updateResponseStatus(response, 'unavailable');
        else if (query.page > 1 && !content.products.items.length)
          updateResponseStatus(response, 'missing');
      }),
    );
};

const loadProduct: ResolveFn<{ state: ProductState; settings: StoreSettings | null }> = (route) => {
  const response = inject(RESPONSE_INIT);
  const api = inject(StorefrontApi);
  return forkJoin({
    state: api.productPage(route.paramMap.get('slug') ?? ''),
    settings: api.settings(),
  }).pipe(tap((content) => updateResponseStatus(response, content.state.status)));
};

function storefront(
  path: string,
  language: Language,
  catalogOnly: boolean,
  collectionKind?: CollectionRoute['kind'],
): Route {
  return {
    path,
    pathMatch: 'full',
    loadComponent: () => import('./features/storefront/home/storefront').then((m) => m.Storefront),
    data: { language, catalogOnly, collectionKind },
    resolve: { language: loadLanguage, content: loadStorefront },
    runGuardsAndResolvers: 'paramsOrQueryParamsChange',
  };
}

function product(path: string, language: Language): Route {
  return {
    path,
    loadComponent: () =>
      import('./features/storefront/product/product-page').then((m) => m.ProductPage),
    data: { language },
    resolve: { language: loadLanguage, content: loadProduct },
  };
}

function notFound(language: Language): Route {
  return {
    path: '**',
    loadComponent: () =>
      import('./features/storefront/not-found/not-found').then((m) => m.NotFound),
    data: { language },
    resolve: { language: loadLanguage },
  };
}

export const routes: Routes = [
  {
    path: 'admin',
    loadChildren: () => import('./features/admin/admin.routes').then((m) => m.adminRoutes),
  },
  storefront('', 'az', false),
  storefront('mehsullar', 'az', true),
  storefront('kateqoriya/:slug', 'az', true, 'category'),
  product('mehsul/:slug', 'az'),
  ...['kisiler', 'qadinlar', 'usaqlar'].map((path) => storefront(path, 'az', true, 'audience')),
  {
    path: 'en',
    children: [
      storefront('', 'en', false),
      storefront('products', 'en', true),
      storefront('category/:slug', 'en', true, 'category'),
      product('product/:slug', 'en'),
      ...['men', 'women', 'kids'].map((path) => storefront(path, 'en', true, 'audience')),
      notFound('en'),
    ],
  },
  notFound('az'),
];
