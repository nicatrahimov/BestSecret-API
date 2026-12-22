import { describe, expect, it } from 'vitest';
import { CartOffer, compareOffers, matchesCart, QuotedLine, readStoredCart } from './cart-model';

const first = 'eeec7b3c-7677-4144-8e59-879706f56433';
const second = '9ea17084-5445-426f-ab8b-17d614ba07ca';
const original: CartOffer = {
  nameAz: 'Ətir',
  nameEn: 'Perfume',
  status: 'ok',
  price: 250,
  salePrice: 199,
};
const quoted = (changes: Partial<QuotedLine> = {}): QuotedLine => ({
  ...original,
  variantId: first,
  quantity: 2,
  slugAz: 'etir',
  slugEn: 'perfume',
  brand: 'Best Secret',
  volume: '100 ml',
  colorAz: null,
  colorEn: null,
  colorCode: null,
  imageKey: null,
  discountPercent: 20,
  lineTotal: 398,
  ...changes,
});

describe('stored cart', () => {
  it('merges duplicates in first-occurrence order and clamps quantity', () => {
    const saved = [
      { variantId: first.toUpperCase(), quantity: 98, price: 200 },
      { variantId: second, quantity: 2 },
      { variantId: first, quantity: 4 },
    ];
    expect(readStoredCart(JSON.stringify(saved))).toEqual([
      { variantId: first, quantity: 99 },
      { variantId: second, quantity: 2 },
    ]);
  });

  it('ignores stale, corrupt or incomplete storage', () => {
    expect(readStoredCart('{')).toEqual([]);
    expect(
      readStoredCart(
        JSON.stringify([
          { variantId: 'missing', quantity: 3 },
          { variantId: second, quantity: -1 },
          { variantId: first, quantity: 1.5 },
          null,
        ]),
      ),
    ).toEqual([]);
  });
});

describe('quoted cart', () => {
  const seen = new Map([[first, original]]);

  it('flags an expired discount even when the base price did not change', () => {
    expect(compareOffers(seen, [quoted({ salePrice: null })])).toEqual([
      expect.objectContaining({ variantId: first, priceChanged: true, stockChanged: false }),
    ]);
  });

  it('flags an unavailable product and retains its previous name', () => {
    expect(
      compareOffers(seen, [
        quoted({ status: 'notFound', nameAz: null, nameEn: null, price: null, salePrice: null }),
      ]),
    ).toEqual([
      expect.objectContaining({ nameAz: 'Ətir', priceChanged: false, stockChanged: true }),
    ]);
  });

  it('does not mistake a quantity edit or first successful quote for a price change', () => {
    expect(compareOffers(seen, [quoted({ quantity: 4 })])).toEqual([]);
    expect(compareOffers(new Map(), [quoted()])).toEqual([]);
  });

  it('checks that the response matches the submitted line order and quantities', () => {
    const quote = { lines: [quoted()], subtotal: 500, total: 398, savings: 102 };
    expect(matchesCart(quote, [{ variantId: first, quantity: 2 }])).toBe(true);
    expect(matchesCart(quote, [{ variantId: first, quantity: 3 }])).toBe(false);
    expect(matchesCart(quote, [{ variantId: second, quantity: 2 }])).toBe(false);
  });
});
