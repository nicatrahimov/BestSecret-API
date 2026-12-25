import {
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  inject,
  input,
  linkedSignal,
} from '@angular/core';
import { RouterLink } from '@angular/router';
import { TranslocoPipe, TranslocoService } from '@jsverse/transloco';
import { catalogPath, homePath, Language, otherLanguage } from '../../../core/catalog-query';
import { MAX_QUANTITY, variantOffer } from '../../../core/cart/cart-model';
import { CartStore } from '../../../core/cart/cart-store';
import { formatCartMoney } from '../../../core/cart/whatsapp-order';
import {
  imagePath,
  localizedName,
  localizedPath,
  ProductContent,
  ProductImage,
  ProductVariant,
} from '../../../core/storefront-api';
import { StorefrontSeo } from '../../../core/storefront-seo';
import { NotFound } from '../not-found/not-found';
import { ProductCard } from '../shared/product-card';
import { StoreFooter } from '../shared/store-footer';
import { StoreHeader } from '../shared/store-header';

export function defaultVariant(variants: ProductVariant[]) {
  return variants.find((variant) => variant.isDefault) ?? variants[0];
}

export function imageCandidates(photo: ProductImage) {
  const sources = new Map<number, string>();
  for (const width of [400, 800, 1600]) {
    const actualWidth = Math.min(width, photo.width);
    if (actualWidth > 0 && !sources.has(actualWidth))
      sources.set(actualWidth, imagePath(photo.fileKey, width));
  }
  return [...sources].map(([width, src]) => src + ' ' + width + 'w').join(', ');
}

export function variantColor(colorHex: string | null) {
  return colorHex && /^#[0-9a-f]{6}$/i.test(colorHex) ? colorHex : null;
}

const TRUST_LINES = [
  { key: 'order', icon: 'M4 20l1.3-4A8 8 0 1 1 8.6 19L4 20Z' },
  { key: 'confirm', icon: 'M12 3.5a8.5 8.5 0 1 0 0 17 8.5 8.5 0 0 0 0-17Zm-4 8.5 3 3 5-6' },
  { key: 'advice', icon: 'M4 5h16v11H11l-5 4v-4H4zM8 9h8M8 12h5' },
];

@Component({
  imports: [RouterLink, TranslocoPipe, StoreHeader, StoreFooter, ProductCard, NotFound],
  templateUrl: './product-page.html',
  styleUrl: './product-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ProductPage {
  readonly language = input.required<Language>();
  readonly content = input.required<ProductContent>();
  protected readonly homePath = homePath;
  protected readonly catalogPath = catalogPath;
  protected readonly localizedName = localizedName;
  protected readonly localizedPath = localizedPath;
  protected readonly imagePath = imagePath;
  protected readonly imageCandidates = imageCandidates;
  protected readonly variantColor = variantColor;
  private readonly seo = inject(StorefrontSeo);
  private readonly transloco = inject(TranslocoService);
  private readonly cart = inject(CartStore);
  protected readonly state = computed(() => this.content().state);
  protected readonly product = computed(() => {
    const state = this.state();
    return state.status === 'ready' ? state.product : null;
  });
  protected readonly selectedImage = linkedSignal(() => this.product()?.images[0]);
  protected readonly selectedVariant = linkedSignal(() =>
    defaultVariant(this.product()?.variants ?? []),
  );
  protected readonly quantity = linkedSignal({
    source: this.selectedVariant,
    computation: () => 1,
  });
  protected readonly maxQuantity = MAX_QUANTITY;
  protected readonly cartLimit = linkedSignal({ source: this.product, computation: () => false });
  protected readonly trustLines = TRUST_LINES;
  protected readonly alternatePath = computed(() => {
    const language = otherLanguage(this.language());
    const product = this.product();
    return product ? localizedPath('product', product, language) : homePath(language);
  });
  protected readonly currency = computed(() => this.content().settings?.currencyCode ?? 'AZN');

  constructor() {
    effect(() => {
      const product = this.product();
      if (!product) return;
      const language = this.language();
      const name = localizedName(product, language);
      const description =
        (language === 'en' ? product.descriptionEn : product.descriptionAz) ||
        this.transloco.translate<string>(
          'seo.productDescription',
          { name, brand: product.brand },
          language,
        );
      const image = product.images[0] ? imagePath(product.images[0].fileKey, 800) : undefined;
      const variant = defaultVariant(product.variants);
      const offer = variant
        ? {
            '@type': 'Offer',
            priceCurrency: this.currency(),
            price: variant.salePrice ?? variant.price,
            availability: 'https://schema.org/' + (variant.inStock ? 'InStock' : 'OutOfStock'),
          }
        : undefined;
      this.seo.update(
        language,
        name + ' | Best Secret',
        description,
        {
          az: localizedPath('product', product, 'az'),
          en: localizedPath('product', product, 'en'),
        },
        true,
        {
          image,
          product: {
            '@context': 'https://schema.org',
            '@type': 'Product',
            name,
            description,
            brand: { '@type': 'Brand', name: product.brand },
            ...(image ? { image: this.seo.absolutePath(image) } : {}),
            ...(offer ? { offers: offer } : {}),
          },
        },
      );
    });
  }

  protected money(value: number) {
    return formatCartMoney(value, this.language(), this.currency());
  }

  protected variantLabel(variant: ProductVariant) {
    return (
      [
        variant.volume,
        this.language() === 'en' ? variant.colorEn : variant.colorAz,
        variant.colorCode,
      ]
        .filter(Boolean)
        .join(' · ') || this.transloco.translate('detail.variant', {}, this.language())
    );
  }

  protected photoAlt(photo: ProductImage) {
    const product = this.product();
    return (
      (this.language() === 'en' ? photo.altEn : photo.altAz) ||
      (product ? localizedName(product, this.language()) : '')
    );
  }

  protected updateQuantity(delta: number) {
    this.quantity.update((quantity) => Math.min(MAX_QUANTITY, Math.max(1, quantity + delta)));
  }

  protected addToCart(variant: ProductVariant) {
    const product = this.product();
    if (!product || !variant.inStock) return;
    const added = this.cart.add(variant.id, this.quantity(), variantOffer(product, variant));
    this.cartLimit.set(!added);
  }
}
