# Best Secret — Project Plan

## Where we are now

**Phases 1 and 3 done (2026-12-20):** POC ready (`poc/index.html`); architecture approved in `docs/superpowers/specs/2026-12-20-best-secret-platform-design.md`. Phase 2 (formal customer feedback) was skipped by decision; Phase 4 (CLAUDE.md) is Task 1 of build plan 1.

**Next action:** review `docs/superpowers/plans/2026-12-20-plan-1-backend-foundation.md`, then start building. Roadmap of all 5 build plans: `docs/superpowers/plans/2026-12-20-best-secret-roadmap.md`.

Workflow (do not skip steps):

```
POC → Customer feedback → Design approval → Architecture → Architecture approval → CLAUDE.md → Build
```

---

## Phase 1 — HTML POC ✅ DONE

- [x] Premium storefront: hero, Men / Women / Kids, dynamic categories
- [x] 25 sample products with volumes, shades, discounts and out-of-stock
- [x] Search, filters, sorting, empty states
- [x] Product details, cart drawer, cart saved in the browser
- [x] WhatsApp checkout to +994 70 340 84 34 with the order message pre-filled
- [x] English / Azerbaijani switch, also applied to the WhatsApp message
- [x] Mobile layout
- [x] Admin preview (demo only, data saved in this browser)

Known POC limits (not bugs):
- Product photos are stock images from Unsplash, not the real products.
- The admin saves to this browser only. There is no backend yet.
- The customer must tap **Send** in WhatsApp. Websites cannot send messages on their own.

---

## Phase 2 — Customer feedback ⏳ NEXT

**Time:** 1 meeting (about 1 hour) + 1 to 3 days of changes.

1. Show the POC to the customer on a laptop **and** a phone.
2. Walk through: home → Women → open a product → add to cart → Order via WhatsApp.
3. Ask these 6 questions and write the answers down:
   - Do you like the colours, fonts and logo style?
   - Are the categories right? What is missing?
   - Which product fields do you need (brand, volume, shade, other)?
   - Is the WhatsApp message format right?
   - Who will add products, and how many products at launch?
   - Do you have real product photos and a logo?
4. Send the feedback list to Claude to update the POC.
5. Repeat until the customer says "approved".

**Done when:** the customer approves the design.

---

## Phase 3 — Architecture discussion

**Time:** 1 to 2 hours of discussion.

Proposal to confirm (not final):

| Area | Proposal |
|---|---|
| Backend | ASP.NET Core Web API (.NET 10 LTS), EF Core, Npgsql |
| Frontend | Angular (current stable), TypeScript, SCSS, Signals |
| Database | PostgreSQL |
| Structure | One API project with feature folders. No microservices |
| Admin login | ASP.NET Core Identity, cookie auth, 1 to 3 admin users |
| Images | S3-compatible storage (for example Cloudflare R2) or server disk |
| SEO | Angular SSR so that Google can index product pages |
| Hosting | 1 VPS + Docker Compose (about $10 to $20 per month) |
| Not needed now | Redis, message brokers, microservices |

Steps:
1. Review the table above together.
2. Decide on the database tables. Likely: Product, ProductVariant, ProductImage, Category, Audience, StoreSettings, Banner, AdminUser.
3. Decide how to store translations (EN/AZ columns vs translation tables).
4. Decide on hosting and the domain.

**Done when:** you approve the architecture.

---

## Phase 4 — CLAUDE.md (project guide)

**Time:** about half a day.

1. Write `CLAUDE.md` with: overview, stack, folder structure, DB tables, API rules, frontend rules, security, design system, coding standards, deployment and roadmap.
2. Review it together.

**Done when:** you approve `CLAUDE.md`.

---

## Phase 5 — Production build

**Total time:** about 5 to 7 weeks for 1 developer.
Do each step, test it, then move to the next.

| # | Step | Time | Done when |
|---|---|---|---|
| 5.1 | Foundation: repo, .NET solution, Angular app, Postgres, Docker | 1–2 days | `docker compose up` runs the API, the web app and the DB |
| 5.2 | Product catalog: entities, migrations, public API | 3–4 days | `GET /api/products` returns filtered data from the DB |
| 5.3 | Admin login: auth, protected routes | 1–2 days | Only a logged-in admin can call `/api/admin/*` |
| 5.4 | Admin panel: products, categories, images, prices, settings | 5–7 days | The owner adds a product with photos and no help |
| 5.5 | Storefront: port the approved POC design to Angular | 5–7 days | It looks like the POC, with live data |
| 5.6 | Cart: state, quantities, saved in the browser, price checks | 1–2 days | The cart survives a refresh and totals are correct |
| 5.7 | WhatsApp checkout: number from settings, EN/AZ message | 0.5 day | A tap opens the chat with the correct order text |
| 5.8 | EN / AZ everywhere: UI, products, categories, SEO tags | 2 days | Every screen switches language |
| 5.9 | Testing: unit, integration, e2e, mobile, accessibility | 3–4 days | Tests pass, no layout bugs on phones |
| 5.10 | Deploy: VPS, domain, HTTPS, backups, monitoring | 1–2 days | The site is live on its domain over HTTPS |

---

## Business rules (apply in every phase)

- Prices cannot be negative.
- The discounted price must be lower than the original price.
- Inactive products never show in the store.
- A product can be in several audiences and categories.
- Colour, colour code and volume are optional.
- Variants (30 / 50 / 100 ml, shades) can have their own price and stock.
- Categories are managed in the admin, never hard-coded.
- No online payment. Orders go through WhatsApp.
- The cart is not cleared when WhatsApp opens.
