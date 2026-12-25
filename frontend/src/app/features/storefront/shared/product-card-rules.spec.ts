import { describe, expect, it } from 'vitest';
import { variantOffer } from '../../../core/cart/cart-model';
import { CatalogProduct, ProductVariant } from '../../../core/storefront-api';
import { cardAction, cardLabel, cardOptions } from './product-card-rules';

const product = (
  values: Partial<Omit<CatalogProduct, 'defaultVariant'>> = {},
  variant: Partial<ProductVariant> = {},
): CatalogProduct => ({
  id: 'product',
  brand: 'Dior',
  nameAz: 'Ətir',
  nameEn: 'Perfume',
  slugAz: 'etir',
  slugEn: 'perfume',
  imageKey: null,
  inStock: true,
  isBestSeller: false,
  isNew: false,
  variantCount: 1,
  ...values,
  defaultVariant: {
    id: 'variant',
    volume: '100 ml',
    colorAz: null,
    colorEn: null,
    colorCode: null,
    colorHex: null,
    price: 310,
    salePrice: 265,
    discountPercent: 15,
    inStock: true,
    isDefault: true,
    ...variant,
  },
});

describe('product card rules', () => {
  it('shows one label: out of stock, then best seller, then new', () => {
    const popular = { isBestSeller: true, isNew: true };
    expect(cardLabel(product({ ...popular, inStock: false }))).toBe('unavailable');
    expect(cardLabel(product(popular))).toBe('bestSeller');
    expect(cardLabel(product({ isNew: true }))).toBe('isNew');
    expect(cardLabel(product())).toBeNull();
  });

  it('describes a single volume and several sizes', () => {
    expect(cardOptions(product())).toEqual({ volume: '100 ml', sizes: 0, shades: 0 });
    expect(cardOptions(product({ variantCount: 2 }))).toEqual({
      volume: '100 ml',
      sizes: 2,
      shades: 0,
    });
  });

  it('counts shades rather than sizes when variants also have a volume', () => {
    expect(
      cardOptions(product({ variantCount: 3 }, { volume: '32 ml', colorEn: 'Beige' })),
    ).toEqual({ volume: null, sizes: 0, shades: 3 });
    expect(cardOptions(product({ variantCount: 2 }, { colorCode: '03' })).shades).toBe(2);
  });

  it('omits options without a volume or shade', () => {
    expect(cardOptions(product({ variantCount: 2 }, { volume: null }))).toEqual({
      volume: null,
      sizes: 0,
      shades: 0,
    });
  });

  it('adds the default variant unless the buyer has to choose', () => {
    expect(cardAction(product())).toBe('add');
    expect(cardAction(product({ variantCount: 2 }))).toBe('add');
    expect(cardAction(product({}, { colorEn: 'Beige' }))).toBe('add');
    expect(cardAction(product({ variantCount: 3 }, { colorEn: 'Beige' }))).toBe('shade');
    expect(cardAction(product({ variantCount: 2 }, { inStock: false }))).toBe('option');
    expect(cardAction(product({ inStock: false }, { inStock: false }))).toBeNull();
  });

  it('creates the cart offer for a variant', () => {
    const item = product();
    expect(variantOffer(item, item.defaultVariant)).toEqual({
      status: 'ok',
      price: 310,
      salePrice: 265,
      nameAz: 'Ətir',
      nameEn: 'Perfume',
      volume: '100 ml',
      colorAz: null,
      colorEn: null,
      colorCode: null,
    });
  });
});
