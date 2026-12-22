import { convertToParamMap } from '@angular/router';
import { describe, expect, it } from 'vitest';
import {
  catalogPagePath,
  catalogPath,
  hasCatalogFilters,
  readCatalogQuery,
  writeCatalogQuery,
} from './core/catalog-query';

describe('storefront catalog routes', () => {
  it('reads Azerbaijani search, category, sort and page parameters', () => {
    const query = readCatalogQuery(
      convertToParamMap({
        q: ' amber  ',
        kat: 'etirler',
        aud: 'men',
        endirim: '1',
        sirala: 'priceAsc',
        page: '2',
      }),
      'az',
    );
    expect(query).toEqual({
      term: 'amber',
      category: 'etirler',
      audience: 'men',
      onSale: true,
      sort: 'priceAsc',
      page: 2,
    });
    expect(writeCatalogQuery(query, 'az')).toEqual({
      q: 'amber',
      kat: 'etirler',
      aud: 'men',
      endirim: '1',
      sirala: 'priceAsc',
      page: 2,
    });
  });

  it('normalizes invalid sort and pagination and uses English parameter names', () => {
    const query = readCatalogQuery(
      convertToParamMap({ cat: 'perfume', sort: 'invalid', page: '-4' }),
      'en',
    );
    expect(catalogPath('en')).toBe('/en/products');
    expect(writeCatalogQuery(query, 'en')).toEqual({
      q: null,
      cat: 'perfume',
      aud: null,
      sale: null,
      sort: null,
      page: null,
    });
  });

  it('preserves discount-only browsing and gives pagination its own URL', () => {
    const query = readCatalogQuery(convertToParamMap({ sale: '1', sort: 'discount' }), 'en');
    expect(hasCatalogFilters(query)).toBe(true);
    expect(writeCatalogQuery(query, 'az')).toMatchObject({ endirim: '1', sirala: 'discount' });
    expect(catalogPagePath('/en/products', 2)).toBe('/en/products?page=2');
    expect(catalogPagePath('/en/products', 1)).toBe('/en/products');
  });
});
