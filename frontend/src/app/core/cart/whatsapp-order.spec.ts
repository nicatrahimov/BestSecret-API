import { describe, expect, it } from 'vitest';
import { CartQuote, QuotedLine } from './cart-model';
import { formatCartMoney, whatsappOrderUrl } from './whatsapp-order';

const perfume: QuotedLine = {
  variantId: 'eeec7b3c-7677-4144-8e59-879706f56433',
  quantity: 2,
  status: 'ok',
  brand: 'Valentino',
  slugAz: 'roma-etir',
  slugEn: 'roma-perfume',
  nameAz: 'Roma Ətri',
  nameEn: 'Roma Perfume',
  imageKey: null,
  volume: '100 ml',
  colorAz: null,
  colorEn: null,
  colorCode: null,
  price: 250,
  salePrice: 199,
  discountPercent: 20,
  lineTotal: 398,
};
const unavailable: QuotedLine = {
  ...perfume,
  variantId: '9ea17084-5445-426f-ab8b-17d614ba07ca',
  status: 'outOfStock',
  nameAz: 'Stokda olmayan',
  nameEn: 'Unavailable',
  lineTotal: 0,
};
const quote: CartQuote = { lines: [unavailable, perfume], subtotal: 500, total: 398, savings: 102 };

describe('WhatsApp order', () => {
  const origin = 'https://bestsecret.az';
  const number = '994703408434';

  it('uses Azerbaijani text, canonical localized links and the confirmed API totals', () => {
    const url = new URL(whatsappOrderUrl(quote, number, 'az', origin)!);
    const text = url.searchParams.get('text')!;
    expect(url.origin + url.pathname).toBe('https://wa.me/' + number);
    expect(text).toContain('1. Valentino Roma Ətri');
    expect(text).toContain('Həcm: 100 ml');
    expect(text).toContain('Qiymət: 199 AZN (əvvəlki qiymət: 250 AZN, −20%)');
    expect(text).toContain('Ümumi qənaət: 102 AZN');
    expect(text).toContain('Cəmi: 398 AZN');
    expect(text).toContain(origin + '/mehsul/roma-etir');
    expect(text).not.toContain('Stokda olmayan');
  });

  it('uses the English path and includes an optional shade and code', () => {
    const shaded = { ...perfume, volume: null, colorEn: 'Rose', colorCode: '03' };
    const text = new URL(
      whatsappOrderUrl({ ...quote, lines: [shaded] }, number, 'en', origin)!,
    ).searchParams.get('text');
    expect(text).toContain('Shade: Rose · 03');
    expect(text).toContain(origin + '/en/product/roma-perfume');
    expect(text).not.toContain('Volume:');
  });

  it('rejects empty and unavailable orders and invalid settings numbers', () => {
    expect(whatsappOrderUrl({ ...quote, lines: [unavailable] }, number, 'az', origin)).toBeNull();
    expect(whatsappOrderUrl({ ...quote, lines: [] }, number, 'en', origin)).toBeNull();
    expect(whatsappOrderUrl(quote, 'https://example.com', 'en', origin)).toBeNull();
  });

  it('formats fractional amounts in the selected language', () => {
    expect(formatCartMoney(19.5, 'az')).toBe('19,5 AZN');
    expect(formatCartMoney(19.5, 'en')).toBe('19.5 AZN');
  });
});
