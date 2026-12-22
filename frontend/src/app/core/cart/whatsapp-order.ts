import { collectionPath, Language } from '../catalog-query';
import { CartQuote, cartLineName } from './cart-model';

const copy = {
  az: {
    greeting: 'Salam, Best Secret! Aşağıdakı məhsulları sifariş etmək istəyirəm:',
    volume: 'Həcm',
    color: 'Rəng',
    quantity: 'Say',
    price: 'Qiymət',
    previous: 'əvvəlki qiymət',
    lineTotal: 'Ara cəm',
    subtotal: 'Ümumi ara cəm',
    savings: 'Ümumi qənaət',
    total: 'Cəmi',
    confirmation: 'Zəhmət olmasa, məhsulların mövcudluğunu təsdiqləyin.',
  },
  en: {
    greeting: 'Hello, Best Secret! I would like to order the following products:',
    volume: 'Volume',
    color: 'Shade',
    quantity: 'Quantity',
    price: 'Price',
    previous: 'previous price',
    lineTotal: 'Line total',
    subtotal: 'Subtotal',
    savings: 'Total savings',
    total: 'Total',
    confirmation: 'Please confirm that the products are available.',
  },
};

export function formatCartMoney(amount: number, language: Language, currency = 'AZN') {
  const locale = language === 'az' ? 'az-AZ' : 'en-AZ';
  return (
    new Intl.NumberFormat(locale, { maximumFractionDigits: 2 }).format(amount) + ' ' + currency
  );
}

export function whatsappOrderUrl(
  quote: CartQuote,
  phone: string,
  language: Language,
  origin: string,
  currency = 'AZN',
) {
  if (!/^\d{8,15}$/.test(phone)) return null;
  const items = quote.lines.filter((line) => line.status === 'ok');
  if (!items.length || items.some((line) => line.price === null || !cartLineName(line, language)))
    return null;

  const words = copy[language];
  const money = (value: number) => formatCartMoney(value, language, currency);
  const entries = items.map((line, i) => {
    const name = cartLineName(line, language);
    const title =
      line.brand && name && !name.toLowerCase().startsWith(line.brand.toLowerCase())
        ? line.brand + ' ' + name
        : name;
    const shade = language === 'en' ? line.colorEn : line.colorAz;
    const color = [shade, line.colorCode].filter(Boolean).join(' · ');
    const slug = (language === 'en' ? line.slugEn : line.slugAz) ?? line.slugAz ?? line.slugEn;
    const price = line.price ?? 0;
    const sale =
      line.salePrice === null
        ? money(price)
        : `${money(line.salePrice)} (${words.previous}: ${money(price)}, −${line.discountPercent}%)`;
    return [
      `${i + 1}. ${title}`,
      ...(line.volume ? [`   - ${words.volume}: ${line.volume}`] : []),
      ...(color ? [`   - ${words.color}: ${color}`] : []),
      `   - ${words.quantity}: ${line.quantity}`,
      `   - ${words.price}: ${sale}`,
      `   - ${words.lineTotal}: ${money(line.lineTotal)}`,
      ...(slug ? ['   ' + new URL(collectionPath('product', language, slug), origin).href] : []),
    ].join('\n');
  });

  const totals = [
    words.subtotal + ': ' + money(quote.subtotal),
    ...(quote.savings > 0 ? [words.savings + ': ' + money(quote.savings)] : []),
    words.total + ': ' + money(quote.total),
  ].join('\n');
  const message = [words.greeting, ...entries, totals, words.confirmation].join('\n\n');
  return 'https://wa.me/' + phone + '?text=' + encodeURIComponent(message);
}
