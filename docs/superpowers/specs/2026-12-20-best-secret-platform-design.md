# Best Secret — Platform Design

- **Date:** 2026-12-20
- **Status:** Draft for approval
- **Inputs:** `PLAN.md`, `poc/index.html` (look and behaviour; the user started implementation on 2026-12-20 and treats it as approved, the formal customer review from PLAN.md Phase 2 has not happened), the original spec, and the backend reference project `C:\Projects\derived-data-report-api`.

---

## 1. Intent and why

Best Secret is a premium perfume and cosmetics retailer in Azerbaijan. The owner wants an online storefront that:

- presents products beautifully (the POC look),
- lets a buyer build a cart and send the order to the store **on WhatsApp**, with no online payment,
- works in **Azerbaijani and English**,
- is managed by a **non-technical owner** through an admin panel (products, categories, prices, discounts, photos, settings) without code changes.

The developer (the user) knows .NET well. The backend must follow the layout and conventions of their existing project `derived-data-report-api` so the code feels familiar. The frontend is Angular, following current Angular best practice.

**Success looks like:** the owner adds a product with photos in the admin without help, it appears in both languages, a buyer finds it in Google, adds it to the cart, and the store receives a correct, readable order in WhatsApp.

## 2. Goals, non-goals, anti-goals

**Goals (v1)**
1. Public storefront matching the POC: home, audience pages (Men/Women/Kids), category pages, catalog with search/filter/sort, product page, cart drawer, WhatsApp checkout.
2. Admin panel: login, dashboard, product CRUD (with variants, photos, translations, flags), category tree CRUD + reorder, store settings, home banners.
3. AZ + EN everywhere: UI text, product and category content, URLs, WhatsApp message.
4. Server-side rendering so both languages are indexed by Google; WhatsApp link previews show the product photo.
5. One-command deployment on a Linux VPS with Docker Compose and automatic HTTPS.
6. A one-time **catalog import**: the initial products and categories come from a scraped website (the user's decision); after launch the owner adds everything through the admin.

**Non-goals (v1)**
- Online payment of any kind.
- Customer accounts, wishlists, reviews.
- Storing orders in the database / order history (orders live only in WhatsApp).
- Stock quantities (only in stock yes/no per variant).
- More than two languages, more than one currency (AZN only).
- Multiple admin roles (all admins are equal).
- An import screen in the admin panel (the import is a developer command, section 7.7).
- The scraper itself: a separate, site-specific tool planned on its own; this design only fixes the file format it must produce.

**Anti-goals (failure even if it "works")**
- A buyer sends a WhatsApp order with a price that is no longer correct.
- The owner needs a developer to add a category, change a price or set a discount.
- The site looks like a generic template rather than the approved POC.
- Enterprise complexity: microservices, message brokers, Redis, CQRS frameworks, MediatR.
- Secrets (DB password, JWT key, admin password) committed to the repository.

## 3. Constraints

- **.NET 10**, Dapper + Npgsql, **PostgreSQL**, DbUp for schema migrations. No EF Core.
- **Angular** (current stable major at the time of scaffolding), TypeScript strict, SCSS.
- **Hosting:** a single Linux VPS, Docker Compose, Caddy for HTTPS. Small budget (≈ $10–20/month).
- **WhatsApp:** click-to-chat (`https://wa.me/<number>?text=<encoded>`). A website cannot send the message itself; the buyer taps Send. Store number: `994703408434` (from settings, never hard-coded in UI code).
- **Languages in the URL:** Azerbaijani is the default at the root; English is under `/en/`.
- Business rules from the spec (section 8) are non-negotiable.

## 4. Decisions and approaches considered

| Topic | Options considered | Decision (by the user) | Why |
|---|---|---|---|
| Data access | **Dapper + raw SQL + DbUp** vs EF Core | Dapper + DbUp | Same style as the reference project; explicit SQL the developer already writes. Cost: more SQL for saving a product with its variants, photos and links. |
| Hosting | **Linux VPS + Docker Compose** vs Windows Server + IIS (like the reference) | Linux VPS + Docker | Cheaper; Angular SSR (Node) runs naturally; standard for this size of shop. Cost: the reference's Windows-service hosting is not reused. |
| Language URLs | **Language in the URL** (AZ at root, `/en/`) vs one URL + stored switch | Language in the URL | Google indexes both languages; shared links open in the sender's language. Cost: more routing work and translated slugs. |
| Initial catalog | Owner types every product vs **import scraped data** | Import scraped data, then admin for everything after | Fast launch with a full catalog. Cost: an import command and a fixed file format (section 7.7). |
| Code hosting / CI | **GitHub + Actions** vs Azure DevOps + Pipelines (like the reference) | GitHub | User's choice. |

Calls made by the designer (the user reviewed and accepted the summary):

- Translations stored as `_en` / `_az` columns, not translation tables (only two languages; simpler queries).
- Every active product has **at least one variant**. Price, sale price and availability live on the variant. An inactive import draft awaiting a valid price may have no variants.
- Admin is part of the same Angular app under `/admin`, lazy-loaded, browser-rendered only.
- Admin auth: username + hashed password, JWT in an httpOnly cookie, first admin seeded from environment variables.
- Photos resized to WebP on upload, stored on a persistent volume, served by Caddy.
- Cart in browser storage; prices and availability re-validated with the API right before WhatsApp opens.
- Tests are added (the reference has none): xUnit + Testcontainers on the backend, Vitest + Playwright on the frontend.

## 5. Architecture overview

```
Browser ──HTTPS──▶ Caddy (VPS, ports 80/443)
                     ├── /api/*, /sitemap.xml, /robots.txt ──▶ api   (.NET 10, port 8080)
                     ├── /images/*                ──▶ static files from the images volume
                     └── everything else          ──▶ web   (Angular SSR, Node, port 4000)
web (SSR) ──http://api:8080──▶ api ──▶ postgres (volume pgdata)
api ──writes──▶ images volume (/data/images)
```

Everything is **same-origin** behind Caddy, so the admin cookie needs no CORS setup.

## 6. Repository layout

```
BestSecret/
  backend/
    BestSecret.slnx
    Directory.Build.props        # net10.0, Nullable, ImplicitUsings, TreatWarningsAsErrors
    Directory.Packages.props     # central package versions
    .editorconfig                # copied from the reference project
    src/   ...                   # see section 7
    tests/ ...
  frontend/                      # Angular workspace (section 10)
  deploy/
    docker-compose.yml           # production
    docker-compose.dev.yml       # local Postgres only
    Caddyfile
    .env.example                 # every variable, no real values
  docs/superpowers/specs/, docs/superpowers/plans/
  poc/index.html                 # reference for the look; not deployed
  PLAN.md
  CLAUDE.md                      # written in Phase 4, before coding
```

## 7. Backend

### 7.1 Conventions copied from the reference project

- Solution folders: `/Applications/`, `/Features/<Name>/`, `/Infrastructure/<Name>/`.
- Each feature = two projects:
  - `BestSecret.<Feature>`: public contracts only: `I<Verb><Thing>Query` / `I<Verb><Thing>Command` interfaces, `sealed record` models, enums, exceptions. No dependencies.
  - `BestSecret.<Feature>.Implementation`: `internal sealed` classes implementing the contracts with raw SQL through the Sql infrastructure, plus `public static class DependencyInjection { AddBestSecret<Feature>(this IServiceCollection) }`.
- One query/command per class, method names `QueryAsync` / `ExecuteAsync`. SQL as raw string literals (`"""`) inside the class.
- Collections returned as `ImmutableList<T>`.
- API: `Startup` class + `ServiceRegistrator` extension methods, controllers in `BestSecret.Api/Features/<Name>/` with `Requests/` records next to them, explicit routes `api/v1/...` on each action, `ProblemDetails`, Scalar for API docs (enabled by config).
- Config: `IBestSecretConfiguration` exposing a `GlobalConfiguration` record tree, bound from `appsettings.json` + environment variables.
- Logging: `IBestSecretLogger` abstraction over NLog; in Docker, NLog writes to the console.
- Not copied: Windows-service hosting, IdentityServer/static-token auth, secrets in `appsettings.json`.

### 7.2 Projects

| Solution folder | Project(s) | Responsibility |
|---|---|---|
| Applications | `BestSecret.Api` | HTTP layer, auth, startup, migrations run at startup, sitemap/robots |
| Features/Products | `BestSecret.Products`, `.Implementation` | Products, variants, product images, product ↔ category/audience links, catalog search, cart validation |
| Features/Categories | `BestSecret.Categories`, `.Implementation` | Category tree CRUD, reorder |
| Features/Audiences | `BestSecret.Audiences`, `.Implementation` | Read audiences (Men/Women/Kids, seeded; edit names only) |
| Features/Settings | `BestSecret.Settings`, `.Implementation` | Store settings, home banners |
| Features/Admins | `BestSecret.Admins`, `.Implementation` | Admin users, password check, first-admin seed |
| Infrastructure/Configuration | `BestSecret.Configuration`, `.Implementation` | Typed configuration |
| Infrastructure/Logging | `BestSecret.Logging`, `.Implementation` | Logger abstraction (NLog) |
| Infrastructure/Sql | `BestSecret.Sql`, `.Implementation` | Connection factory, generic query/command helpers, **transactions**, DbUp runner + embedded `Migrations/*.sql` |
| Infrastructure/Storage | `BestSecret.Storage`, `.Implementation` | Save/delete image files, WebP resizing (SkiaSharp, MIT licence) |
| Tests | `BestSecret.Api.IntegrationTests`, `BestSecret.<Feature>.Tests` as needed | See section 11 |

Dependency rule: `Api` → `*.Implementation` → contracts + infrastructure contracts. Implementations never reference other implementations; a feature that needs another feature's data uses that feature's contract interface.

**Transactions:** saving a product writes several tables. The Sql infrastructure must offer a way to run several commands in one Npgsql transaction (the reference has `ITransactionScopeQuery`; the exact mechanism is left to the builder). A failed product save must leave no partial rows or orphan files.

### 7.3 Data model (PostgreSQL)

All tables use `snake_case`, `id` as `uuid` primary key (generated in C# with `Guid.CreateVersion7()`), `created_at` / `updated_at timestamptz`.

**categories**
`id, parent_id (nullable, FK categories, ON DELETE SET NULL), sort_order int, name_az, name_en, slug_az, slug_en, image_key (nullable), is_active bool`
Unique: `slug_az`, `slug_en`. Index: `(parent_id, sort_order)`. Depth limit: 2 levels (category → subcategory), enforced by the API.
*Designer's call:* an inactive category is hidden from menus, the category grid, the catalog filter tree, its own page (404) and the sitemap; if a parent is inactive its children are hidden too. **Products are not hidden** by category state: they stay visible through audience pages, search and their other categories.

**audiences**
`id, code ('men'|'women'|'kids', unique), sort_order, name_az, name_en, slug_az, slug_en, tagline_az, tagline_en, image_key`
Seeded by migration. Admin may edit names, taglines and image, not add/delete.

**products**
`id, brand, name_az, name_en, slug_az, slug_en, description_az, description_en, is_active, is_featured, is_best_seller, is_new, sort_order, search_text, external_ref (nullable)`
Unique: `slug_az`, `slug_en`, `external_ref` (where not null; the source URL or id from the import, so a re-import updates instead of duplicating). `search_text` = normalized lowercase text of brand, both names, both category names, variant volumes/colours/codes; rebuilt by the API on every save. Index: GIN trigram on `search_text` (`pg_trgm`).

**product_variants**
`id, product_id (FK, cascade), sort_order, volume (nullable, e.g. '100 ml'), color_az, color_en, color_code (e.g. '03'), color_hex (e.g. '#d9b08c'), price numeric(10,2), sale_price numeric(10,2) nullable, in_stock bool, is_default bool`
The database requires `price > 0` and `sale_price IS NULL OR (sale_price >= 0 AND sale_price < price)`. The save command and the partial unique index `WHERE is_default` enforce one default per product with variants. Active products must have ≥ 1 variant.

**product_images**
`id, product_id (FK, cascade), sort_order, file_key, alt_az, alt_en, width, height`
The first by `sort_order` is the main image.

**product_categories** `(product_id, category_id)` PK both, cascade both.
**product_audiences** `(product_id, audience_id)` PK both, cascade both. A product needs ≥ 1 audience and ≥ 1 category (API validation).

**store_settings** (single row, `id = 1`)
`whatsapp_number (digits only), phone_display, email, address_az, address_en, instagram_url, facebook_url, tiktok_url, currency_code ('AZN')`

**banners**
`id, sort_order, is_active, title_az, title_en, subtitle_az, subtitle_en, button_text_az, button_text_en, link_url, image_key`
Used for the home hero. If no active banner exists, the frontend shows the built-in hero from the POC.

**admin_users**
`id, username (unique, case-insensitive), password_hash, created_at, last_login_at`

Migrations: numbered `0001_initial_schema.sql`, `0002_seed_audiences.sql`, … embedded in `BestSecret.Sql.Implementation`, run by DbUp at API startup **before** the app accepts requests; the API exits if a migration fails. A separate dev-only seed (the POC's 25 products and 8 categories) runs only when `ASPNETCORE_ENVIRONMENT=Development`.

### 7.4 API

All routes are `api/v1/...`. JSON uses camelCase. Errors are `ProblemDetails`; validation errors are `ValidationProblemDetails` with field keys matching request properties. Public responses include **both languages** (`nameAz`, `nameEn`); the frontend picks.

**Public (anonymous)**

| Method | Route | Purpose |
|---|---|---|
| GET | `api/v1/audiences` | Audiences with product counts |
| GET | `api/v1/categories` | Active category tree with product counts |
| GET | `api/v1/products` | Paged catalog. Query: `audience`, `category` (includes subcategories), `q`, `onSale`, `featured`, `bestSeller`, `isNew`, `sort` (`recommended`, `priceAsc`, `priceDesc`, `name`, `discount`), `page`, `pageSize` (max 60). Only active products. |
| GET | `api/v1/products/by-slug/{slug}` | Product detail by AZ or EN slug; 404 if missing or inactive |
| POST | `api/v1/cart/validate` | Body `{ "lines": [ { "variantId", "quantity" } ] }` → per line: current price, sale price, availability, active, product/variant display data; plus totals. Unknown/inactive items flagged, not errors. |
| GET | `api/v1/settings` | Public store settings |
| GET | `api/v1/banners` | Active banners |
| GET | `/sitemap.xml`, `/robots.txt` | Generated from active products and categories, both languages, with `hreflang` alternates |

"Recommended" sort = in stock first, then featured, best seller, new, then `sort_order`. Discount % = `round((1 - sale/price) * 100)`, computed by the API and returned.

**Admin (authorized; cookie)**

| Method | Route | Purpose |
|---|---|---|
| POST | `api/v1/admin/auth/login` | Username + password → sets cookie. Rate-limited (5 / minute / IP). |
| POST | `api/v1/admin/auth/logout` | Clears cookie |
| GET | `api/v1/admin/auth/me` | Current admin or 401 |
| GET | `api/v1/admin/dashboard` | Totals: products, active, discounted, featured, out of stock, categories; products per top-level category |
| GET | `api/v1/admin/products` | Paged list incl. inactive; search + filters |
| GET | `api/v1/admin/products/{id}` | Full product for the editor |
| POST | `api/v1/admin/products` | Create (product + variants + category/audience links in one transaction) |
| PUT | `api/v1/admin/products/{id}` | Full replace of product, variants and links in one transaction |
| PATCH | `api/v1/admin/products/{id}/flags` | Toggle `isActive/isFeatured/isBestSeller/isNew` from the list |
| DELETE | `api/v1/admin/products/{id}` | Delete product, its rows and image files |
| POST | `api/v1/admin/products/{id}/images` | Multipart upload, 1–10 files |
| PUT | `api/v1/admin/products/{id}/images/order` | Reorder |
| DELETE | `api/v1/admin/products/{id}/images/{imageId}` | Delete one |
| GET/POST/PUT/DELETE | `api/v1/admin/categories[/{id}]` | Category CRUD. Delete (designer's call): subcategories move up to the deleted category's parent; product links move to the parent too. Deleting a **top-level** category that is the **only** category of some products is refused with `409` and the count of those products, so rule 3 always holds. |
| PUT | `api/v1/admin/categories/order` | Reorder siblings |
| POST | `api/v1/admin/categories/{id}/image` | Upload category image |
| GET/PUT | `api/v1/admin/audiences[/{id}]` | Edit names/taglines; `POST .../{id}/image` for the image |
| GET/PUT | `api/v1/admin/settings` | Store settings |
| GET/POST/PUT/DELETE | `api/v1/admin/banners[/{id}]` | Banner CRUD + `POST .../{id}/image` |
| GET/POST/DELETE | `api/v1/admin/users[/{id}]` | List, add, delete admins (designer's call). An admin cannot delete themselves; the last admin cannot be deleted. |
| PUT | `api/v1/admin/users/{id}/password` | Set a new password for any admin (covers "forgot password" without a developer) |
| PUT | `api/v1/admin/auth/password` | Change own password (current + new) |

Slugs: generated from the name on create (Azerbaijani letters transliterated: ə→e, ı→i, ö→o, ü→u, ş→s, ç→c, ğ→g), editable by the admin, unique per language; a collision gets a numeric suffix.

### 7.5 Authentication and security

- Password hashing: `PasswordHasher<T>` from `Microsoft.Extensions.Identity.Core` (no full Identity, no EF).
- On login the API issues a JWT (HMAC key from env, 8-hour lifetime) in a cookie `bs_admin`: `HttpOnly`, `Secure`, `SameSite=Strict`, `Path=/api`. JwtBearer reads the token from that cookie.
- All `api/v1/admin/*` routes require authorization; everything else is anonymous.
- First admin: if `admin_users` is empty at startup, create one from `ADMIN__USERNAME` / `ADMIN__PASSWORD` env vars; log a warning if they are missing. Further admins are managed in the admin panel (Users screen); passwords: minimum 10 characters.
- Uploads: max 10 MB per file; accepted only if SkiaSharp can decode it as JPEG, PNG or WebP (the extension and content type are not trusted); stored under generated names only.
- Input validation on every request record (DataAnnotations, like the reference), plus business-rule checks in commands.
- Secrets only via environment variables / `.env` on the server (`.env` is git-ignored; `.env.example` is committed).
- Security headers set by Caddy (HSTS, `X-Content-Type-Options`, `Referrer-Policy`, a CSP that allows only self + Google Fonts).

### 7.6 Images

Storage key layout on the `images` volume: `products/{productId}/{imageId}-{w}.webp` for `w ∈ {400, 800, 1600}` (smaller originals are not upscaled), same scheme for `categories/`, `audiences/`, `banners/`. The DB stores the key without size; the frontend builds `srcset` from it. Caddy serves `/images/*` with long cache headers (`immutable`); a replaced image gets a new id, so caches never go stale.

### 7.7 Catalog import (designer's call)

- **Who runs it:** a developer, once before launch (and again if needed), as a command of the API image: `docker compose run --rm api import /data/import/catalog.json [--dry-run]`. Not an admin feature.
- **Input:** one JSON file, the contract between the scraper and the shop:
  ```json
  {
    "categories": [{ "key": "perfume-men", "parentKey": null, "nameAz": "Kişi ətirləri", "nameEn": "Men's perfume" }],
    "products": [{
      "externalRef": "https://source.example/p/123",
      "brand": "Dior", "nameAz": "...", "nameEn": "...",
      "descriptionAz": "...", "descriptionEn": "...",
      "categoryKeys": ["perfume-men"], "audienceCodes": ["men"],
      "imageUrls": ["https://.../1.jpg"],
      "variants": [{ "volume": "100 ml", "colorAz": null, "colorEn": null, "colorCode": null, "colorHex": null,
                     "price": 250, "salePrice": 199, "inStock": true }]
    }]
  }
  ```
- **Behaviour:**
  - Categories are matched by `key` → generated slug; existing ones are reused.
  - Products are matched by `externalRef`: new ones are created, existing ones updated (images re-downloaded only when the URL list changed).
  - Each product goes through the **same save command and validation** as the admin editor (one transaction per product). A failing product is reported and skipped; the rest continue.
  - Images are downloaded with a timeout and size limit, then resized like uploads (section 7.6).
  - A product missing either language, a category, an audience or a valid price is imported **inactive** so the owner can complete it in the admin. The admin product list gets a "needs attention" filter for inactive products with missing fields.
  - `--dry-run` validates and prints counts (new / updated / inactive / errors) without writing anything.
- **Output:** a summary in the console and a JSON report file next to the input.

## 8. Business rules

1. Prices are positive; a sale price is ≥ 0 and strictly lower than the price (DB check + API validation).
2. Inactive products never appear in public endpoints, the sitemap, or cart validation results (they are flagged as unavailable).
3. A product belongs to ≥ 1 audience and ≥ 1 category; it may belong to several of each.
4. Colour, colour code and volume are optional per variant; the UI shows only what exists.
5. Each variant has its own price, sale price and availability.
6. Filtering by a category includes its subcategories. Inactive categories are hidden; their products are not (section 7.3).
7. Categories, audiences' texts, settings and banners are managed in the admin; nothing is hard-coded in the UI.
8. Checkout is impossible with an empty cart or with only unavailable items.
9. The cart is not cleared when WhatsApp opens.
10. The WhatsApp message is generated in the language of the page the buyer is on.

## 9. WhatsApp checkout flow

1. Buyer taps **Order via WhatsApp** in the cart drawer.
2. Frontend calls `POST api/v1/cart/validate` with the cart lines.
3. If anything changed (price, sale ended, out of stock, product removed), the cart updates and a notice lists the changes; the buyer taps the button again to continue. Unavailable lines are excluded from the message.
4. Frontend builds the message (format below) and opens `https://wa.me/{whatsappNumber}?text={encodeURIComponent(message)}` in a new tab/app.
5. A toast tells the buyer to tap **Send** in WhatsApp.

Message format (AZ example; EN mirrors the POC):
```
Salam, Best Secret! Aşağıdakı məhsulları sifariş etmək istəyirəm:

1. Valentino Born in Roma Intense
   - Həcm: 100 ml
   - Say: 2
   - Qiymət: 199 AZN (əvvəlki qiymət: 250 AZN, -20%)
   - Ara cəm: 398 AZN

Ümumi qənaət: 102 AZN
Cəmi: 398 AZN

Zəhmət olmasa, məhsulların mövcudluğunu təsdiqləyin.
```
The message also includes a link to each product page (in the buyer's language) so the owner can open it from WhatsApp.

## 10. Frontend

### 10.1 Stack and conventions

- Angular current stable, created with `ng new --ssr`, strict mode, standalone components only, `ChangeDetectionStrategy.OnPush`, signals for state (`signal`, `computed`, `resource`/`httpResource` where suitable), `inject()` instead of constructor injection, built-in control flow (`@if`, `@for`), typed reactive forms, functional guards/interceptors, zoneless change detection if it is the default of the chosen version.
- ESLint (angular-eslint) + Prettier; Vitest for unit tests; Playwright for e2e.
- Translations: **Transloco** with `az.json` and `en.json` (UI text only; product/category content comes from the API).
- No NgRx: small signal-based stores (`CartStore`, `LanguageService`, `SettingsStore`).

### 10.2 Folder structure

```
frontend/src/app/
  core/          api clients, config, interceptors, LanguageService, SeoService, storage wrapper (SSR-safe)
  shared/ui/     design-system components: button, icon, price, badge, product-card, quantity-stepper,
                 drawer, modal, toast, empty-state, skeleton, language-switch
  shared/util/   money formatting, slug helpers, whatsapp-message builder (pure functions, unit tested)
  layout/        store-shell (header, footer, mobile menu, cart drawer), admin-shell
  features/storefront/  home, audience, category, catalog, product, search
  features/admin/       login, dashboard, products (list + editor), categories, audiences, banners, settings
  styles/        tokens.scss (POC colours, typography, spacing, radii, shadows), base, utilities
```

### 10.3 Routes

| Page | Azerbaijani (default) | English |
|---|---|---|
| Home | `/` | `/en` |
| Audience | `/kisiler`, `/qadinlar`, `/usaqlar` (from audience slugs) | `/en/men`, `/en/women`, `/en/kids` |
| Category | `/kateqoriya/{slug_az}` | `/en/category/{slug_en}` |
| Catalog / search | `/mehsullar?q=&kat=&aud=&endirim=1&sirala=` | `/en/products?q=&cat=&aud=&sale=1&sort=` |
| Product | `/mehsul/{slug_az}` | `/en/product/{slug_en}` |
| Admin | `/admin/...` (no language prefix; admin UI language remembered in the browser) | — |
| Not found | 404 page in the current language, HTTP 404 from SSR | |

- The language switch links to the **same page in the other language** (uses the other slug for products and categories).
- Each SSR page sets `<html lang>`, title, meta description, canonical URL, `hreflang` alternates (`az`, `en`, `x-default` → AZ), and Open Graph tags (product photo, name, price) so WhatsApp/Facebook link previews look good.
- Product pages include `Product` JSON-LD (name, image, brand, offers in AZN, availability).

### 10.4 Storefront behaviour

Matches the POC: hero (banner from API or built-in), audience cards, category grid, featured / offers / best sellers / new arrivals rails, trust strip, footer with WhatsApp contact and socials from settings. Catalog with search (debounced, URL-synced), audience chips, category tree with counts, "discounted only" switch, sort, active-filter chips, empty states, paging ("Load more"). Product page with gallery, variant selector (volume chips or shade swatches), quantity, add to cart, description, details. Cart drawer as in the POC. Mobile: filter sheet, bottom-sheet modals, no horizontal overflow, `prefers-reduced-motion` respected, keyboard and focus management as in the POC.

Cart storage: `localStorage` key `bestsecret.cart.v1`, lines `{ variantId, quantity }` only; display data comes from `cart/validate` (also called when the drawer opens). Accessed only in the browser (SSR-safe).

### 10.5 Admin

Screens: login; dashboard (stat cards + products per category); products list (search, filters, flag toggles, delete with confirm); product editor (AZ and EN fields side by side, slug fields, categories multi-select from the tree, audiences checkboxes, variants table with add/remove/reorder and default selection, image upload with drag-and-drop reorder and per-image alt text, flags, live price/discount preview); categories (tree with add, rename, move up/down, subcategory, image, delete with confirm); audiences (texts + image); banners; settings (WhatsApp number, contacts, socials, change own password); users (list, add, delete, set password). Unsaved-changes guard on the editor. Every destructive action asks for confirmation. Admin UI available in AZ and EN.

## 11. Testing

**Backend**
- Integration tests with `WebApplicationFactory` + **Testcontainers PostgreSQL**: migrations apply on an empty DB; each endpoint's happy path and main failure (validation, 404, 401); product save is atomic; inactive products are hidden; cart validation detects price changes and unavailable items; category delete re-parents children; import creates then updates (no duplicates on re-run), imports incomplete products as inactive, and `--dry-run` writes nothing.
- Unit tests for pure logic: slug generation/transliteration, search-text normalization, discount %, sort order.

**Frontend**
- Vitest: WhatsApp message builder (both languages, totals, savings, optional fields), money formatting, `CartStore` (add/merge/remove/quantity limits 1–99), route/slug helpers.
- Playwright e2e against the Docker stack with the dev seed: browse AZ → switch to EN keeps the page; search "03" finds the foundation; add two variants → cart totals correct → checkout opens a `wa.me/994703408434` URL whose decoded text matches the expected message; admin login → create product with a photo → visible on the storefront in both languages; mobile viewport smoke test.

**Definition of done for each plan step:** builds with zero warnings (`TreatWarningsAsErrors`), tests green, lint clean.

## 12. Deployment and operations

- `deploy/docker-compose.yml` services: `postgres` (current major, volume `pgdata`), `api` (multi-stage .NET image, runs migrations on start, volume `images`), `web` (Angular SSR Node image, `API_INTERNAL_URL=http://api:8080`), `caddy` (ports 80/443, `Caddyfile`, read-only `images` volume, `caddy_data` volume for certificates), `backup` (nightly `pg_dump` + images archive to a `backups` volume, 14-day retention).
- Environment variables (all in `.env.example`): DB connection, `JWT__SIGNINGKEY`, `ADMIN__USERNAME`, `ADMIN__PASSWORD`, `SITE__BASEURL`, `DOMAIN`, `API__DOCSENABLED` (false in production).
- Health: `GET /api/health` (DB reachable) used by Compose healthchecks.
- Local development: `docker compose -f deploy/docker-compose.dev.yml up -d` (Postgres only), API via `dotnet run` / IDE, frontend via `ng serve` with a proxy for `/api` and `/images`.
- Repository on **GitHub** (the user's decision). CI with **GitHub Actions** on every push and pull request: backend build + tests (Testcontainers runs on the Ubuntu runner's Docker), frontend lint + unit tests + build, Playwright e2e against the Compose stack.
- Deploy: on the VPS, `git pull && docker compose up -d --build`; the VPS pulls with a read-only GitHub deploy key. Automated deploy from Actions is left for later.

## 13. Left to the builder

- Exact Sql-infrastructure API for transactions and multi-mapping (keep the reference's naming style).
- NLog configuration details, Scalar theme.
- Component-level styling details, as long as they match the POC tokens and look.
- Pagination page size default (suggest 24), debounce timings, image quality settings.
- Exact Transloco key names.
- The order of migration files beyond `0001`/`0002`.

## 14. Later (not v1, noted only)

- Saving orders in the database for history and statistics.
- WhatsApp Business API (automatic messages) — requires Meta verification and a paid plan.
- Stock quantities, product reviews, wishlists, customer accounts.
