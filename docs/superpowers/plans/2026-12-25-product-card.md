# Product Card ("Vitrin") Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** One product card with labels, discount and add to cart on every storefront list.

**Architecture:** Pure functions decide the label, volume line and action. A standalone `ProductCard` renders them and calls `CartStore`. `Storefront` uses it for the catalog grid and the shelves.

**Tech Stack:** Angular 22 (signals, OnPush), Transloco, Vitest, Playwright.

**Spec:** [2026-12-25-product-card-design.md](../specs/2026-12-25-product-card-design.md)

## Global Constraints

- Frontend only. No API or database changes.
- AZ and EN text in `az.json` and `en.json`.
- Lint and Prettier clean. No horizontal overflow at 320–1280 px.
- The user commits this work, so tasks have no commit step.

## Review Focus

- Default variant sold out while another is available: the card offers a choice instead of adding a sold-out item (Task 1).
- Shades that also have a volume, such as foundation: counted as shades, not sizes (Task 1).
- Several variants without a volume or shade: no broken "null" text (Task 1).
- Full cart: the card explains why nothing was added (Task 3).
- Product without a photo: the monogram tile still shows (Task 2, existing e2e catalog has no photos).

### Task 1: Card rules

**Files:** create `frontend/src/app/features/storefront/shared/product-card-rules.ts` and `.spec.ts`; modify `core/storefront-api.ts`, `core/cart/cart-model.ts`.

**Interfaces, produces:**
- `CatalogProduct` gains `isNew: boolean`, `variantCount: number`, `defaultVariant: ProductVariant`
- `cardLabel(product): 'unavailable' | 'bestSeller' | 'isNew' | null`
- `cardOptions(product): { volume: string | null; sizes: number; shades: number }` (0 means not shown)
- `cardAction(product): 'add' | 'shade' | 'option' | null`
- `variantOffer(names, variant): CartOffer` in `cart-model.ts`, also used by the product page

- [ ] Write the spec with one case per row of the design tables, then see it fail
- [ ] Implement, then see it pass with `npx ng test --watch=false`

### Task 2: Card component and shared text

**Files:** create `shared/product-card.ts`, `.html`, `.scss`; modify `home/storefront.{ts,html,scss}`, `product/product-page.{ts,html}`, `cart/cart-drawer.html`, `core/{az,en}.json`.

**Interfaces, produces:** `<app-product-card [product] [language] [currency] />`

- [ ] Build the component from the approved mockup. The name link covers the card and the action is its sibling
- [ ] Replace both copies of the card markup and delete their old styles
- [ ] Use `formatCartMoney` for every storefront price and `lang="en"` on uppercase brands
- [ ] `npx ng build` succeeds

### Task 3: End-to-end checks

**Files:** modify `e2e/storefront.spec.ts`, `e2e/admin.spec.ts`, `e2e/catalog.json` (second foundation shade).

- [ ] Point card selectors at `.product-card a`
- [ ] Add tests: add from a card opens the cart at `80 AZN`; a shaded product opens its page; a full cart shows the limit message
- [ ] Run lint, Prettier, Vitest, build, Playwright and the overflow sweep, then review screenshots
