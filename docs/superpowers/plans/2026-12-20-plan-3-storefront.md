# Plan 3 — Storefront

The Angular storefront consumes the Plan 1 public API and displays content managed through the Plan 2 admin API. The platform design sections 9–11 define the checkout and search behavior. The storefront follows the approved POC, including its ivory and gold palette, typography, arched hero and circular accent image. Search and category controls stay next to the results. Motion extends the POC through brief hero, focus and product transitions. Reduced motion uses the same controls and content.

## Delivery steps

1. **SSR foundation and discovery.** Added a standalone Angular workspace with Transloco, Vitest, ESLint, and Prettier. SSR serves the bilingual landing and catalog pages. Search, filters, sort, and pagination use URL state and the public API. Product cards offer a quick view and a link to the full product page.
2. **Collection and product pages.** Implemented audience and category landing pages, localized product permalinks with variant selection, responsive galleries, and four homepage product rails. The language switch uses alternate slugs. SSR returns HTTP 404 for missing entries and 503 when required catalog data is unavailable. Localized pages have canonical and alternate URLs, Open Graph tags and Product JSON-LD.
3. **Cart and WhatsApp.** Implemented the POC-style drawer with browser storage for variant IDs and quantities only. The drawer reads a fresh quote from `POST /api/v1/cart/validate`, and every checkout action repeats the check. Price or availability changes update the drawer and require a new confirmation. The order uses the store settings number, localized product links, and API totals for available lines. The cart stays intact after opening WhatsApp.
4. **Complete and verify the storefront.** Verified both languages against the seeded API, including all 80 URLs in the local sitemap, localized metadata, empty results, and missing pages. Catalog pagination uses links, and filtered URLs are marked `noindex, follow`. Verified narrow mobile layouts, reduced motion, keyboard navigation, cart focus, and the WhatsApp validation flow in Chrome. The cross-stack Playwright CI job belongs to Plan 5.

## Implementation notes

- Browser requests use the same public host. SSR reads the backend from `API_INTERNAL_URL`. Browser hydration reuses public responses from SSR. The development proxy targets port 5080.
- The built-in hero and audience cards use the original POC photos as defaults. An active banner or configured audience image supplies the corresponding managed photo. Product images come from the API. The text and display font stacks cover Ə and ə using locally served fonts.
- Page-level search controls use `q`, `kat` or `cat`, `aud`, `endirim` or `sale`, `sirala` or `sort`, and `page`. The API remains the source of product selection, ordering, and category descendants.
