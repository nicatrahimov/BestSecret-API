import { describe, expect, it } from 'vitest';
import { CatalogProduct, relatedProducts } from './storefront-api';

const item = (slugAz: string, inStock = true): CatalogProduct => ({
  id: slugAz,
  brand: 'Dior',
  nameAz: slugAz,
  nameEn: slugAz,
  slugAz,
  slugEn: slugAz + '-en',
  imageKey: null,
  inStock,
  isBestSeller: false,
  isNew: false,
  variantCount: 1,
  defaultVariant: {
    id: slugAz,
    volume: null,
    colorAz: null,
    colorEn: null,
    colorCode: null,
    colorHex: null,
    price: 10,
    salePrice: null,
    discountPercent: 0,
    inStock,
    isDefault: true,
  },
});

describe('related products', () => {
  it('leaves out the current product and sold-out products', () => {
    const items = [item('one'), item('current'), item('gone', false), item('two')];
    expect(relatedProducts(item('current'), items).map((product) => product.id)).toEqual([
      'one',
      'two',
    ]);
  });

  it('stops at four and keeps the shop order', () => {
    const items = ['a', 'b', 'c', 'd', 'e'].map((slug) => item(slug));
    expect(relatedProducts(item('current'), items).map((product) => product.id)).toEqual([
      'a',
      'b',
      'c',
      'd',
    ]);
  });
});
