import { CatalogProduct } from '../../../core/storefront-api';

export type CardLabel = 'unavailable' | 'bestSeller' | 'isNew';
export type CardAction = 'add' | 'shade' | 'option';

function hasShadeChoice({ variantCount, defaultVariant }: CatalogProduct) {
  return (
    variantCount > 1 &&
    Boolean(defaultVariant.colorAz || defaultVariant.colorEn || defaultVariant.colorCode)
  );
}

export function cardLabel(product: CatalogProduct): CardLabel | null {
  if (!product.inStock) return 'unavailable';
  if (product.isBestSeller) return 'bestSeller';
  return product.isNew ? 'isNew' : null;
}

export function cardOptions(product: CatalogProduct) {
  if (hasShadeChoice(product)) return { volume: null, sizes: 0, shades: product.variantCount };
  const volume = product.defaultVariant.volume;
  return {
    volume,
    sizes: volume && product.variantCount > 1 ? product.variantCount : 0,
    shades: 0,
  };
}

export function cardAction(product: CatalogProduct): CardAction | null {
  if (!product.inStock) return null;
  if (hasShadeChoice(product)) return 'shade';
  return product.defaultVariant.inStock ? 'add' : 'option';
}
