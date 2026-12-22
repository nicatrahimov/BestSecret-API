import { ChangeDetectionStrategy, Component, computed, inject, input } from '@angular/core';
import { IsActiveMatchOptions, Params, RouterLink, RouterLinkActive } from '@angular/router';
import { TranslocoPipe } from '@jsverse/transloco';
import { catalogPath, homePath, Language, otherLanguage } from '../../../core/catalog-query';
import { CartStore } from '../../../core/cart/cart-store';

@Component({
  selector: 'app-store-header',
  imports: [RouterLink, RouterLinkActive, TranslocoPipe],
  templateUrl: './store-header.html',
  styleUrl: './store-header.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class StoreHeader {
  protected readonly cart = inject(CartStore);
  readonly language = input.required<Language>();
  readonly alternatePath = input.required<string>();
  readonly alternateParams = input<Params>({});
  readonly localSearch = input(true);
  protected readonly homePath = homePath;
  protected readonly catalogPath = catalogPath;
  protected readonly alternateLanguage = computed(() => otherLanguage(this.language()));
  protected readonly exactPage: IsActiveMatchOptions = {
    paths: 'exact',
    queryParams: 'ignored',
    fragment: 'ignored',
    matrixParams: 'ignored',
  };
}
