import { describe, expect, it } from 'vitest';
import { defaultVariant, imageCandidates, variantColor } from './product-page';
import { ProductVariant } from '../../../core/storefront-api';

const variant = (id: string, isDefault: boolean): ProductVariant => ({
  id,
  isDefault,
  volume: null,
  colorAz: null,
  colorEn: null,
  colorCode: null,
  colorHex: null,
  price: 20,
  salePrice: null,
  discountPercent: 0,
  inStock: true,
});

describe('product presentation', () => {
  it('uses the configured default variant while preserving API order', () => {
    expect(defaultVariant([variant('first', false), variant('second', true)])?.id).toBe('second');
    expect(defaultVariant([variant('first', false)])?.id).toBe('first');
    expect(defaultVariant([])).toBeUndefined();
  });

  it('uses the original size for capped WebP variants', () => {
    expect(
      imageCandidates({
        id: 'one',
        fileKey: 'products/item/photo',
        altAz: null,
        altEn: null,
        width: 670,
        height: 530,
      }),
    ).toBe('/images/products/item/photo-400.webp 400w, /images/products/item/photo-800.webp 670w');
  });

  it('accepts hexadecimal swatches only', () => {
    expect(variantColor('#c38585')).toBe('#c38585');
    expect(variantColor('red')).toBeNull();
  });
});
