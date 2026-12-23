# Best Secret — Implementation Roadmap

**Spec:** `docs/superpowers/specs/2026-12-20-best-secret-platform-design.md`

The spec covers five subsystems. Each one gets its own plan, and each plan ends in working, tested software. Plans are written one at a time: the next plan is written when the previous one is merged, so it builds on real code and not on guesses.

| # | Plan | Ends with | Status |
|---|---|---|---|
| 1 | **Backend foundation + public API** (`2026-12-20-plan-1-backend-foundation.md`) | Solution in the reference layout, DbUp schema, every public `api/v1` endpoint, sitemap/robots, dev seed, CI green | Written |
| 2 | Admin API | Login (JWT cookie), first-admin seed, admin users, product/category/audience/banner/settings CRUD, image upload + WebP resizing, dashboard | Written |
| 3 | [Storefront (Angular SSR)](2026-12-20-plan-3-storefront.md) | All public pages in AZ + EN, cart, WhatsApp checkout, SEO tags, Vitest tests | Implemented and verified locally |
| 4 | [Admin panel (Angular)](2026-12-22-plan-4-admin-panel.md) | All admin screens from spec §10.5 | Implemented and verified locally |
| 5 | [Import, deployment, e2e](2026-12-23-plan-5-import-deployment.md) | `import` command (spec §7.7), Docker images, production Compose + Caddy + backups, Playwright e2e in CI | Implemented and verified locally |

Separate (not in these plans): the scraper, which depends on the site being scraped. It must output the JSON format in spec §7.7.
