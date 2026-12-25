import { ChangeDetectionStrategy, Component, computed, inject, input, signal } from '@angular/core';
import { Params, RouterLink } from '@angular/router';
import { TranslocoPipe } from '@jsverse/transloco';
import { catalogPath, homePath, Language, otherLanguage } from '../../../core/catalog-query';
import { CartStore } from '../../../core/cart/cart-store';
import { StoreDetails } from '../../../core/storefront-api';
import { CategoryDrawer } from './category-drawer';

@Component({
  selector: 'app-store-header',
  imports: [RouterLink, TranslocoPipe, CategoryDrawer],
  templateUrl: './store-header.html',
  styleUrl: './store-header.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class StoreHeader {
  protected readonly cart = inject(CartStore);
  readonly language = input.required<Language>();
  readonly content = input.required<StoreDetails>();
  readonly currentCategory = input<string>();
  readonly alternatePath = input.required<string>();
  readonly alternateParams = input<Params>({});
  readonly localSearch = input(true);
  protected readonly homePath = homePath;
  protected readonly catalogPath = catalogPath;
  protected readonly alternateLanguage = computed(() => otherLanguage(this.language()));
  protected readonly menuOpen = signal(false);
}
