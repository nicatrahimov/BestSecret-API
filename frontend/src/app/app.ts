import { DOCUMENT } from '@angular/common';
import {
  afterNextRender,
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  Injector,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { NavigationEnd, Router, RouterOutlet } from '@angular/router';
import { filter, pairwise } from 'rxjs';
import { CartDrawer } from './features/storefront/cart/cart-drawer';

@Component({
  selector: 'app-root',
  imports: [RouterOutlet, CartDrawer],
  template: '<router-outlet /> @if (!inAdmin()) { <app-cart-drawer /> }',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class App {
  private readonly router = inject(Router);
  protected readonly inAdmin = computed(
    () =>
      this.router.lastSuccessfulNavigation()?.finalUrl?.root.children['primary']?.segments[0]
        ?.path === 'admin',
  );

  constructor() {
    const router = this.router;
    const document = inject(DOCUMENT);
    const injector = inject(Injector);
    router.events
      .pipe(
        filter((event): event is NavigationEnd => event instanceof NavigationEnd),
        pairwise(),
        takeUntilDestroyed(),
      )
      .subscribe(([previous, current]) => {
        const [previousPath] = previous.urlAfterRedirects.split(/[?#]/);
        const [currentPath] = current.urlAfterRedirects.split(/[?#]/);
        if (previousPath === currentPath || router.parseUrl(current.urlAfterRedirects).fragment)
          return;
        afterNextRender(
          () => {
            const main = document.getElementById('main');
            main?.focus({ preventScroll: true });
            document.defaultView?.scrollTo({ top: 0, behavior: 'instant' });
          },
          { injector },
        );
      });
  }
}
