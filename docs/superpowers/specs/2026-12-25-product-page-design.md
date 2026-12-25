# Product page: trust lines, related products and footer ("Sakit")

- **Date:** 2026-12-25
- **Status:** Approved 2026-12-25
- **Size:** small, frontend only
- **Builds on:** [Product card redesign](2026-12-25-product-card-design.md)

## Intent

The product page ends after the description. A buyer who hesitates finds no explanation of how ordering works, no other products and no contact details, because the footer exists only on the home and catalog pages. This change answers those questions quietly, without making the page feel like a sales pitch.

## Goals

1. Three trust lines directly under the "Add to cart" button.
2. Up to four related products, shown with the new product card.
3. One light footer on the home, catalog, audience, category and product pages.
4. The main product photo sits on the same cream background as the cards.

## Non-goals

- API, database or admin panel changes. Store settings already hold every contact field.
- A WhatsApp question button about one product (variant C), a trust band (variant B), delivery or return terms.
- Moving the gallery, variants, quantity or description.
- A footer on the 404 and 503 pages.

## Approaches

| Option | Trade-off |
|---|---|
| **A. Sakit (chosen by the user)** | Trust text sits where the buyer decides and adds little height. It is less noticeable than a band. |
| B. Butik zolağı | Full-width band with four items and a dark footer. More visible, but separated from the button. |
| C. Məsləhətçi | WhatsApp question button, three ordering steps and a dark footer. Most personal, but the longest page. |

## Trust lines

They appear in this order, each with a line icon:

| AZ | EN |
|---|---|
| **WhatsApp ilə sifariş** — Qeydiyyat və onlayn ödəniş yoxdur. | **Order via WhatsApp** — No sign-up and no online payment. |
| **Əvvəlcə təsdiq** — Məhsulun mövcudluğunu sizə WhatsApp-da təsdiqləyirik. | **Confirmed first** — We confirm availability with you on WhatsApp. |
| **Fərdi məsləhət** — Notlar və hədiyyə seçimi barədə bizdən soruşun. | **Personal advice** — Ask us about notes and choosing a gift. |

The second and third lines are promises the shop has to keep. The text is part of the translations, not editable in the admin panel.

## Related products

- **Heading:** "Oxşar məhsullar" / "Related products", with a "Hamısına bax" / "View all" link to the category.
- **Source:** the product's first category, the same one the breadcrumb shows, in the shop's recommended order.
- **Rules:** the current product and sold-out products are left out. At most four are shown.
- **Nothing to show** (no category, no other product, or the request fails): the section is omitted. The product page itself still opens.
- **Layout:** four columns, two at 800 px and below, so four cards never leave one alone on a row.

## Footer

| Column | Content |
|---|---|
| Brand | Logo, one sentence about the shop, social links |
| Mağaza / Shop | All products and the audiences |
| Kateqoriyalar / Categories | Up to six top-level categories |
| Əlaqə / Contact | Phone, WhatsApp, email, address |

Below the columns: the copyright line with the current year, and a link to the same page in the other language.

- An empty setting is not shown, and a column with nothing in it disappears. Only the phone and WhatsApp numbers are filled in by the initial database setup. Email, address and social links appear once they are entered in the admin panel.
- The address follows the page language. If only one language is filled in, that one is shown.
- Phone opens a call, email opens a mail app, WhatsApp and social links open in a new tab.
- If settings, categories or audiences fail to load, the rest of the footer still appears.
- Phones: brand across the full width, shop and categories side by side, then contact.

## Product photo

The main photo uses the card's cream background with the white blended in. This replaces the white background set recently on this page. Photos in the cart and the small thumbnails stay on white. A photo with a coloured background still shows its own rectangle.

## Building it

- `StoreFooter`, a standalone component in `features/storefront/shared/`, replaces the footer in `storefront.html`.
- `StoreSettings` in `storefront-api.ts` gains the contact fields the API already returns.
- The product route also loads categories and audiences, in parallel with the product. Related products need the product's category, so they load after it, on the server, and are part of the first HTML.
- That extra request adds a little time to opening a product. It uses the existing 4-second limit and never blocks the page with an error.
- The category buttons under the description stay. The mockup left them out, but they are the only links to a product's second and later categories.

## Tests

- Vitest: related products leave out the current and sold-out ones and stop at four; empty footer settings are dropped; the address falls back to the other language.
- Playwright: trust lines and related products on a product page; a related card opens its product; the page works when related products fail; the footer appears on the home and product pages and hides empty fields.
- Lint, Prettier, build, and a check for horizontal overflow at 320–1280 px.
