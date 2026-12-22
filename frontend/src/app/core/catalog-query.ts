import { ParamMap } from '@angular/router';

export type Language = 'az' | 'en';
export type CatalogSort = 'recommended' | 'name' | 'priceAsc' | 'priceDesc' | 'discount';

export interface CatalogQuery {
  term: string;
  category: string;
  audience: string;
  onSale: boolean;
  sort: CatalogSort;
  page: number;
}

export const homePath = (language: Language) => (language === 'en' ? '/en' : '/');
export const catalogPath = (language: Language) =>
  language === 'en' ? '/en/products' : '/mehsullar';
export const otherLanguage = (language: Language): Language => (language === 'en' ? 'az' : 'en');

export function collectionPath(
  kind: 'audience' | 'category' | 'product',
  language: Language,
  slug: string,
) {
  const code = encodeURIComponent(slug);
  if (kind === 'audience') return homePath(language).replace(/\/$/, '') + '/' + code;
  if (kind === 'category') return (language === 'en' ? '/en/category/' : '/kateqoriya/') + code;
  return (language === 'en' ? '/en/product/' : '/mehsul/') + code;
}

export function readCatalogQuery(params: ParamMap, language: Language): CatalogQuery {
  const sort = params.get(language === 'en' ? 'sort' : 'sirala');
  const page = Number(params.get('page'));
  return {
    term: (params.get('q') ?? '').trim().slice(0, 100),
    category: (params.get(language === 'en' ? 'cat' : 'kat') ?? '').slice(0, 80),
    audience: (params.get('aud') ?? '').slice(0, 80),
    onSale: params.get(language === 'en' ? 'sale' : 'endirim') === '1',
    sort:
      sort === 'name' || sort === 'priceAsc' || sort === 'priceDesc' || sort === 'discount'
        ? sort
        : 'recommended',
    page: Number.isSafeInteger(page) && page > 0 ? Math.min(1_000_000, page) : 1,
  };
}

export function writeCatalogQuery(query: CatalogQuery, language: Language) {
  return {
    q: query.term.trim() || null,
    [language === 'en' ? 'cat' : 'kat']: query.category || null,
    aud: query.audience || null,
    [language === 'en' ? 'sale' : 'endirim']: query.onSale ? '1' : null,
    [language === 'en' ? 'sort' : 'sirala']: query.sort === 'recommended' ? null : query.sort,
    page: query.page > 1 ? query.page : null,
  };
}

export const hasCatalogFilters = (query: CatalogQuery) =>
  Boolean(
    query.term || query.category || query.audience || query.onSale || query.sort !== 'recommended',
  );

export const catalogPagePath = (path: string, page: number) =>
  page > 1 ? path + '?page=' + page : path;
