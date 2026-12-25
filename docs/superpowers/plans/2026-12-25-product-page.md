# Product Page ("Sakit") Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [x]`) syntax for tracking.

**Goal:** Trust lines, related products and a shared footer on the product page.

**Architecture:** The product route loads the product, then its related products, with store details in parallel. Pure functions choose related products and contact links. `StoreFooter` renders the footer on every storefront page.

**Tech Stack:** Angular 22 (signals, OnPush, SSR), Transloco, Vitest, Playwright.

**Spec:** [2026-12-25-product-page-design.md](../specs/2026-12-25-product-page-design.md)

## Global Constraints

- Frontend only. No API or database changes.
- AZ and EN text in `az.json` and `en.json`, with the exact trust text from the spec.
- Lint and Prettier clean. No horizontal overflow at 320–1280 px.
- The user commits this work, so tasks have no commit step.

## Review Focus

- Related card clicked at the bottom of the page: the next product opens at its top. `app.ts` already does this; a test guards it (Task 4).
- Related request fails: the product still opens, without the section (Task 2, Playwright).
- Cart limit message shown, then another product opened: the message is gone (Task 2).
- Blank or space-only settings: no empty footer rows (Task 1, Vitest).
- Settings, categories or audiences missing: the rest of the footer still shows (Task 3).

### Task 1: Rules

**Files:** modify `core/storefront-api.ts`; create `core/storefront-related.spec.ts`, `features/storefront/shared/footer-contact.ts` and `.spec.ts`.

**Interfaces, produces:**
- `StoreSettings` gains `phoneDisplay`, `email`, `addressAz`, `addressEn`, `instagramUrl`, `facebookUrl`, `tiktokUrl`, all `string | null`
- `relatedProducts(product: LocalizedSlug, items: CatalogProduct[]): CatalogProduct[]`
- `StorefrontApi.productContent(slug: string, language: Language): Observable<ProductContent>` with `state`, `related`, `settings`, `categories`, `audiences`
- `footerContact(settings: StoreSettings, language: Language)` returning `phone` and `email` (`{ label, href } | null`), `whatsapp: string`, `address: string | null`, `social: { label, href }[]`

- [x] Write the specs, see them fail, implement, see them pass

### Task 2: Product page

**Files:** modify `app.routes.ts`, `product/product-page.{ts,html,scss}`, `shared/product-card.scss`, `styles.scss`, `core/{az,en}.json`.

- [x] Load `productContent` in the route
- [x] Trust lines after the buy button; related grid (four columns, two at 800 px and below)
- [x] Cream photo background from a shared `--tile` token
- [x] Opening another product clears the cart limit message

### Task 3: Shared footer

**Files:** create `shared/store-footer.{ts,html,scss}`; modify `home/storefront.{ts,html,scss}`.

**Interfaces, produces:** `<app-store-footer [language] [content] [alternatePath] [alternateParams] />`

- [x] Replace the footer in `storefront.html`, remove its styles, add it to the product page

### Task 4: End-to-end checks

**Files:** modify `e2e/storefront.spec.ts`, `e2e/catalog.json` (one more perfume and one sold-out perfume).

- [x] Tests for trust lines, related products, a failed related request and the footer
- [x] Lint, Prettier, Vitest, build, Playwright, overflow sweep and screenshots
