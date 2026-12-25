export const CART_STORAGE_KEY = 'bestsecret.cart.v1';
export const MAX_CART_LINES = 100;
export const MAX_QUANTITY = 99;

const variantIdPattern = /^[a-f\d]{8}-(?:[a-f\d]{4}-){3}[a-f\d]{12}$/i;

export interface CartLine {
  variantId: string;
  quantity: number;
}

export type CartStatus = 'ok' | 'outOfStock' | 'notFound';

export interface CartOffer {
  status: CartStatus;
  price: number | null;
  salePrice: number | null;
  nameAz: string | null;
  nameEn: string | null;
  volume?: string | null;
  colorAz?: string | null;
  colorEn?: string | null;
  colorCode?: string | null;
}

export function variantOffer(
  names: Pick<CartOffer, 'nameAz' | 'nameEn'>,
  variant: Omit<CartOffer, 'status' | 'nameAz' | 'nameEn'>,
): CartOffer {
  return {
    status: 'ok',
    price: variant.price,
    salePrice: variant.salePrice,
    nameAz: names.nameAz,
    nameEn: names.nameEn,
    volume: variant.volume,
    colorAz: variant.colorAz,
    colorEn: variant.colorEn,
    colorCode: variant.colorCode,
  };
}

export interface QuotedLine extends CartLine, CartOffer {
  slugAz: string | null;
  slugEn: string | null;
  brand: string | null;
  imageKey: string | null;
  volume: string | null;
  colorAz: string | null;
  colorEn: string | null;
  colorCode: string | null;
  discountPercent: number;
  lineTotal: number;
}

export interface CartQuote {
  lines: QuotedLine[];
  subtotal: number;
  total: number;
  savings: number;
}

export interface CartChange extends CartOffer {
  variantId: string;
  priceChanged: boolean;
  stockChanged: boolean;
}

export function readStoredCart(json: string | null): CartLine[] {
  let value: unknown;
  try {
    value = JSON.parse(json ?? 'null');
  } catch {
    return [];
  }
  if (!Array.isArray(value)) return [];

  const merged = new Map<string, number>();
  for (const item of value) {
    if (!item || typeof item !== 'object') continue;
    const { variantId, quantity } = item as Partial<CartLine>;
    if (
      !variantId ||
      typeof variantId !== 'string' ||
      !variantIdPattern.test(variantId) ||
      typeof quantity !== 'number' ||
      !Number.isInteger(quantity) ||
      quantity < 1
    )
      continue;
    const id = variantId.toLowerCase();
    if (!merged.has(id) && merged.size >= MAX_CART_LINES) continue;
    merged.set(id, Math.min(MAX_QUANTITY, (merged.get(id) ?? 0) + quantity));
  }
  return [...merged].map(([variantId, quantity]) => ({ variantId, quantity }));
}

export function matchesCart(quote: CartQuote, lines: CartLine[]) {
  return (
    Array.isArray(quote.lines) &&
    quote.lines.length === lines.length &&
    quote.lines.every(
      (line, index) =>
        line.variantId === lines[index].variantId && line.quantity === lines[index].quantity,
    )
  );
}

export function compareOffers(previous: Map<string, CartOffer>, lines: QuotedLine[]): CartChange[] {
  return lines.flatMap((line) => {
    const before = previous.get(line.variantId);
    const stockChanged = before ? before.status !== line.status : line.status !== 'ok';
    const priceChanged =
      !!before &&
      before.price !== null &&
      line.price !== null &&
      (before.price !== line.price || before.salePrice !== line.salePrice);
    if (!stockChanged && !priceChanged) return [];
    return [
      {
        variantId: line.variantId,
        status: line.status,
        price: line.price,
        salePrice: line.salePrice,
        nameAz: line.nameAz ?? before?.nameAz ?? null,
        nameEn: line.nameEn ?? before?.nameEn ?? null,
        volume: line.volume ?? before?.volume,
        colorAz: line.colorAz ?? before?.colorAz,
        colorEn: line.colorEn ?? before?.colorEn,
        colorCode: line.colorCode ?? before?.colorCode,
        stockChanged,
        priceChanged,
      },
    ];
  });
}

export function cartLineName(needsName: CartOffer, language: 'az' | 'en') {
  return (
    (language === 'en' ? needsName.nameEn : needsName.nameAz) ??
    needsName.nameAz ??
    needsName.nameEn
  );
}
