function validMoney(value: number, minimum: number) {
  return (
    Number.isFinite(value) &&
    value >= minimum &&
    value <= 99_999_999.99 &&
    Math.round(value * 100) / 100 === value
  );
}

export function priceError(price: number | null, salePrice: number | null) {
  if (price === null || !validMoney(price, 0.01)) return 'invalidPrice';
  if (salePrice !== null && (!validMoney(salePrice, 0) || salePrice >= price)) return 'invalidSale';
  return null;
}

export function discountPercent(price: number | null, salePrice: number | null) {
  if (price === null || salePrice === null || priceError(price, salePrice)) return null;
  const priceCents = Math.round(price * 100);
  const saleCents = Math.round(salePrice * 100);
  return Math.round(((priceCents - saleCents) * 100) / priceCents);
}
