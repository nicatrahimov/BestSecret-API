import { DOCUMENT, isPlatformBrowser } from '@angular/common';
import { afterNextRender, computed, inject, Injectable, PLATFORM_ID, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { EMPTY, forkJoin, map, of, Subject, switchMap, timer } from 'rxjs';
import { Language } from '../catalog-query';
import { StorefrontApi, StoreSettings } from '../storefront-api';
import { SITE_ORIGIN } from '../storefront-seo';
import {
  CART_STORAGE_KEY,
  CartChange,
  CartLine,
  CartOffer,
  CartQuote,
  compareOffers,
  matchesCart,
  MAX_CART_LINES,
  MAX_QUANTITY,
  readStoredCart,
} from './cart-model';
import { whatsappOrderUrl } from './whatsapp-order';

interface CartRequest {
  lines: CartLine[];
  language?: Language;
}

@Injectable({ providedIn: 'root' })
export class CartStore {
  private readonly api = inject(StorefrontApi);
  private readonly document = inject(DOCUMENT);
  private readonly browser = isPlatformBrowser(inject(PLATFORM_ID));
  private readonly siteOrigin = inject(SITE_ORIGIN);
  private readonly requests = new Subject<CartRequest | null>();
  private readonly offers = new Map<string, CartOffer>();
  private readonly storedLines = signal<CartLine[]>([]);
  private readonly checkedQuote = signal<CartQuote | null>(null);
  private readonly shownChanges = signal<CartChange[]>([]);
  private readonly drawerVisible = signal(false);
  private readonly pending = signal(false);
  private readonly issue = signal<'validation' | 'settings' | null>(null);
  private readonly handoff = signal(false);
  private readonly storeCurrency = signal('AZN');
  private loaded = false;

  readonly lines = this.storedLines.asReadonly();
  readonly quote = this.checkedQuote.asReadonly();
  readonly changes = this.shownChanges.asReadonly();
  readonly open = this.drawerVisible.asReadonly();
  readonly busy = this.pending.asReadonly();
  readonly problem = this.issue.asReadonly();
  readonly whatsAppOpened = this.handoff.asReadonly();
  readonly currency = this.storeCurrency.asReadonly();
  readonly count = computed(() => this.lines().reduce((sum, line) => sum + line.quantity, 0));
  readonly canOrder = computed(
    () => !this.busy() && this.quote()?.lines.some((line) => line.status === 'ok') === true,
  );

  readonly rows = computed(() => {
    const quotes = new Map(this.quote()?.lines.map((line) => [line.variantId, line]));
    return this.lines().map((line) => ({
      ...line,
      quote: quotes.get(line.variantId),
      offer: this.offers.get(line.variantId),
    }));
  });

  constructor() {
    afterNextRender(() => this.load());
    this.requests
      .pipe(
        switchMap((request) =>
          request
            ? timer(request.language ? 0 : 120).pipe(
                switchMap(() =>
                  forkJoin({
                    quote: this.api.validateCart(request.lines),
                    settings: request.language ? this.api.settings() : of(null),
                  }),
                ),
                map((result) => ({ request, ...result })),
              )
            : EMPTY,
        ),
        takeUntilDestroyed(),
      )
      .subscribe(({ request, quote, settings }) => this.accept(request, quote, settings));
  }

  add(variantId: string, quantity: number, offer: CartOffer): boolean {
    this.load();
    const id = variantId.toLowerCase();
    const lines = this.lines();
    const existing = lines.find((line) => line.variantId === id);
    if (!existing && lines.length >= MAX_CART_LINES) return false;
    if (!this.offers.has(id)) this.offers.set(id, offer);
    if (existing) this.setQuantity(id, existing.quantity + quantity);
    else this.save([...lines, { variantId: id, quantity: Math.min(MAX_QUANTITY, quantity) }]);
    this.show();
    return true;
  }

  setQuantity(variantId: string, quantity: number) {
    const lines = this.lines();
    if (!lines.some((line) => line.variantId === variantId)) return;
    const next =
      quantity < 1
        ? lines.filter((line) => line.variantId !== variantId)
        : lines.map((line) =>
            line.variantId === variantId
              ? { variantId, quantity: Math.min(quantity, MAX_QUANTITY) }
              : line,
          );
    this.save(next);
  }

  remove(variantId: string) {
    this.setQuantity(variantId, 0);
  }

  clear() {
    this.save([]);
  }

  show() {
    this.load();
    if (!this.open()) {
      this.drawerVisible.set(true);
      this.refresh();
    }
  }

  close() {
    this.drawerVisible.set(false);
    this.cancel();
  }

  refresh() {
    this.request();
  }

  checkout(language: Language) {
    if (this.canOrder()) this.request(language);
  }

  private request(language?: Language) {
    if (!this.browser || !this.lines().length) return;
    this.pending.set(true);
    this.issue.set(null);
    this.handoff.set(false);
    this.requests.next({ lines: this.lines(), language });
  }

  private accept(request: CartRequest, quote: CartQuote | null, settings: StoreSettings | null) {
    this.pending.set(false);
    if (!quote || !matchesCart(quote, request.lines)) {
      this.checkedQuote.set(null);
      this.issue.set('validation');
      return;
    }

    const changes = compareOffers(this.offers, quote.lines);
    for (const line of quote.lines) {
      const previous = this.offers.get(line.variantId);
      this.offers.set(line.variantId, {
        ...line,
        nameAz: line.nameAz ?? previous?.nameAz ?? null,
        nameEn: line.nameEn ?? previous?.nameEn ?? null,
        volume: line.volume ?? previous?.volume,
        colorAz: line.colorAz ?? previous?.colorAz,
        colorEn: line.colorEn ?? previous?.colorEn,
        colorCode: line.colorCode ?? previous?.colorCode,
      });
    }
    this.checkedQuote.set(quote);
    if (changes.length) {
      const merged = new Map(this.changes().map((change) => [change.variantId, change]));
      for (const change of changes) {
        const earlier = merged.get(change.variantId);
        merged.set(change.variantId, {
          ...change,
          priceChanged: change.priceChanged || earlier?.priceChanged === true,
          stockChanged: change.stockChanged || earlier?.stockChanged === true,
        });
      }
      this.shownChanges.set([...merged.values()]);
    }

    if (settings) this.storeCurrency.set(settings.currencyCode);
    if (!request.language || changes.length || !this.canOrder()) return;

    const url =
      settings &&
      whatsappOrderUrl(
        quote,
        settings.whatsappNumber,
        request.language,
        this.siteOrigin,
        settings.currencyCode,
      );
    if (!url) {
      this.issue.set('settings');
      return;
    }
    this.shownChanges.set([]);
    this.openWhatsApp(url);
  }

  private openWhatsApp(url: string) {
    const window = this.document.defaultView;
    if (!window) return;
    this.handoff.set(true);
    const tab = window.open('about:blank', '_blank');
    if (tab) {
      tab.opener = null;
      tab.location.replace(url);
    } else {
      window.location.assign(url);
    }
  }

  private load() {
    if (!this.browser || this.loaded) return;
    this.loaded = true;
    try {
      this.storedLines.set(
        readStoredCart(this.document.defaultView?.localStorage.getItem(CART_STORAGE_KEY) ?? null),
      );
    } catch {
      // Storage can be unavailable in private or restricted browser sessions.
    }
  }

  private save(lines: CartLine[]) {
    this.cancel();
    this.storedLines.set(lines);
    this.checkedQuote.set(null);
    this.issue.set(null);
    this.handoff.set(false);
    const ids = new Set(lines.map((line) => line.variantId));
    this.shownChanges.update((changes) => changes.filter((change) => ids.has(change.variantId)));
    for (const id of this.offers.keys()) {
      if (!ids.has(id)) this.offers.delete(id);
    }
    if (this.browser) {
      try {
        this.document.defaultView?.localStorage.setItem(CART_STORAGE_KEY, JSON.stringify(lines));
      } catch {
        // The in-memory cart remains usable if persistence is blocked.
      }
    }
    if (this.open()) this.refresh();
  }

  private cancel() {
    this.requests.next(null);
    this.pending.set(false);
  }
}
