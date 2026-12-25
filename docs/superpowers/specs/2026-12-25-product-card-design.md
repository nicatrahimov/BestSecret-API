# Product card redesign ("Vitrin")

- **Date:** 2026-12-25
- **Status:** Approved 2026-12-25
- **Size:** small, frontend only

## Intent

The product card repeats on the home page, catalog, audience and category pages. Today it shows a hard white square on a cream page, omits the discount, "New" and "Best seller" labels, and cannot add to the cart. The new card keeps the boutique look and lets a buyer add a product directly.

## Goals

1. One card, used in the catalog grid and in all four home page shelves. The shelves currently use a reduced copy without the old price or stock state.
2. The product photo sits on a warm cream tile instead of a white square.
3. The card shows brand, name, volume or shade count, price, old price, discount and one label.
4. Add to cart from the card.
5. Prices read `265 AZN` and brands read `DIOR` across the storefront.

## Non-goals

- API or database changes. `GET /api/v1/products` already returns every field needed.
- Footer, product page layout, trust strip, related products. These are separate changes.
- Choosing a shade or size inside the card.

## Approaches

| Option | Trade-off |
|---|---|
| **A. Vitrin (chosen by the user)** | Cream tile, quiet labels. The button appears on hover on desktop and is always visible on touch screens. |
| B. Butik | Arched frame and centred text. Distinctive, but taller and without a cart button. |
| C. Tez alış | Button always visible, price first. Closer to an ordinary online shop. |

## Behaviour

**Label**, top left, only one: out of stock, otherwise best seller, otherwise new.

**Discount**, top right: the discount of the variant whose price is shown (the default variant).

**Volume line:**

| Product | Line |
|---|---|
| One variant with a volume | `100 ml` |
| Several sizes | `100 ml · 2 həcm` / `100 ml · 2 sizes` |
| Several variants with a shade | `3 rəng çaları` / `3 shades` |
| No volume or shade | line omitted |

**Button:**

| Case | Button | Action |
|---|---|---|
| Default variant in stock, no shade choice | Səbətə əlavə et / Add to cart | Adds one of the default variant and opens the cart |
| Several variants with a shade | Rəng seç / Choose shade | Opens the product page |
| Default variant out of stock, another in stock | Seçim et / Choose option | Opens the product page |
| Everything out of stock | none | Photo is faded |

If the cart is full (100 lines), the card shows the existing cart limit message.

**Layout:** four columns, three below 800 px and two below 640 px, as today. On touch or narrow screens the button is a 44 px round bag icon with an accessible name.

**Accessibility:** the whole card opens the product through one link, and the button is a separate control beside that link, not nested in it. The button also appears on keyboard focus. Reduced motion is respected.

**Photos:** the white background is blended into the tile. A photo with a coloured background still shows its own rectangle.

## Building it

- A standalone `ProductCard` component in `features/storefront/shared/` replaces both copies of the markup. Its styles move out of `storefront.scss`.
- `formatCartMoney` replaces the two separate price formatters in the storefront and product page, so the search suggestions and product page match too.
- Brand text gets `lang="en"`, which stops the browser turning `i` into `İ` in capitals. This covers the card, product page and cart.
- New AZ and EN labels go in `az.json` and `en.json`.

## Tests

- Vitest: label priority, volume line and button choice for each row in the tables above.
- Playwright: existing card selectors are updated, plus one test that adds a product from its card and one that a shaded product opens its page.
- Lint, Prettier, build, and a check for horizontal overflow at 320–1280 px.
