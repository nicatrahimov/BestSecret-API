import { ChangeDetectionStrategy, Component, computed, inject, input, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { TranslocoPipe } from '@jsverse/transloco';
import { variantOffer } from '../../../core/cart/cart-model';
import { CartStore } from '../../../core/cart/cart-store';
import { formatCartMoney } from '../../../core/cart/whatsapp-order';
import { Language } from '../../../core/catalog-query';
import {
  CatalogProduct,
  imagePath,
  localizedName,
  localizedPath,
} from '../../../core/storefront-api';
import { cardAction, cardLabel, cardOptions } from './product-card-rules';

@Component({
  selector: 'app-product-card',
  imports: [RouterLink, TranslocoPipe],
  templateUrl: './product-card.html',
  styleUrl: './product-card.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ProductCard {
  readonly product = input.required<CatalogProduct>();
  readonly language = input.required<Language>();
  readonly currency = input('AZN');

  private readonly cart = inject(CartStore);
  protected readonly imagePath = imagePath;
  protected readonly variant = computed(() => this.product().defaultVariant);
  protected readonly name = computed(() => localizedName(this.product(), this.language()));
  protected readonly path = computed(() =>
    localizedPath('product', this.product(), this.language()),
  );
  protected readonly label = computed(() => cardLabel(this.product()));
  protected readonly options = computed(() => cardOptions(this.product()));
  protected readonly action = computed(() => cardAction(this.product()));
  protected readonly cartLimit = signal(false);

  protected money(value: number) {
    return formatCartMoney(value, this.language(), this.currency());
  }

  protected addToCart() {
    const variant = this.variant();
    this.cartLimit.set(!this.cart.add(variant.id, 1, variantOffer(this.product(), variant)));
  }
}
