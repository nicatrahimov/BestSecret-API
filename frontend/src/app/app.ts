import { DOCUMENT, ViewportScroller } from '@angular/common';
import {
  afterNextRender,
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  Injector,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { NavigationEnd, NavigationStart, Router, RouterOutlet } from '@angular/router';
import { filter, pairwise } from 'rxjs';
import { CartDrawer } from './features/storefront/cart/cart-drawer';

@Component({
  selector: 'app-root',
  imports: [RouterOutlet, CartDrawer],
  template: '<router-outlet /> @if (!inAdmin()) { <app-cart-drawer /> }',
  host: { '(window:pagehide)': 'viewport.setHistoryScrollRestoration("auto")' },
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class App {
  private readonly router = inject(Router);
  protected readonly viewport = inject(ViewportScroller);
  protected readonly inAdmin = computed(
    () =>
      this.router.lastSuccessfulNavigation()?.finalUrl?.root.children['primary']?.segments[0]
        ?.path === 'admin',
  );

  constructor() {
    const router = this.router;
    const document = inject(DOCUMENT);
    const injector = inject(Injector);
    const viewport = this.viewport;
    const positions = new Map<string, [number, number]>();
    let isHistoryNavigation = false;
    router.events
      .pipe(
        filter((event): event is NavigationStart => event instanceof NavigationStart),
        takeUntilDestroyed(),
      )
      .subscribe((event) => {
        // The browser would smooth-scroll the old page and compete with the position set below.
        // Reloads still use the browser's own position, see pagehide.
        viewport.setHistoryScrollRestoration('manual');
        positions.set(router.url, viewport.getScrollPosition());
        isHistoryNavigation = Boolean(event.restoredState);
      });
    router.events
      .pipe(
        filter((event): event is NavigationEnd => event instanceof NavigationEnd),
        pairwise(),
        takeUntilDestroyed(),
      )
      .subscribe(([previous, current]) => {
        const [previousPath] = previous.urlAfterRedirects.split(/[?#]/);
        const [currentPath] = current.urlAfterRedirects.split(/[?#]/);
        // Back and forward return to where the buyer left the page; other links open at the top.
        const position = isHistoryNavigation ? positions.get(current.urlAfterRedirects) : undefined;
        const isSamePage =
          previousPath === currentPath ||
          Boolean(router.parseUrl(current.urlAfterRedirects).fragment);
        if (isSamePage && !position) return;
        afterNextRender(
          () => {
            if (!isSamePage) document.getElementById('main')?.focus({ preventScroll: true });
            viewport.scrollToPosition(position ?? [0, 0], { behavior: 'instant' });
          },
          { injector },
        );
      });
  }
}
