# Plan 1 — rulings and deferred items

Plan 1 (backend foundation + public API) ran as subagent-driven development. During that run, Claude made the decisions below on the owner's behalf. The final whole-branch review sorted the open items by when they should be handled. Anything marked "fix before merge" was fixed in the final fix wave (commits 5b097fd, 8b58c05, c047dce).

## Rulings made during execution

Each ruling gives the decision, then the reason, then the cost if it turns out wrong.

1. **Edit the existing `.gitignore` instead of creating it.**
   - Why: the file already existed from the first commit.
   - Cost if wrong: none.
2. **Program.cs catches with `catch (Exception ex) when (ex is not HostAbortedException)`.**
   - Why: the reference's catch-all breaks WebApplicationFactory.
   - Cost if wrong: a one-line change.
3. **BestSecret.Api has `InternalsVisibleTo("BestSecret.Api.IntegrationTests")`.**
   - Why: the dev seeder is internal and the tests call it.
   - Cost if wrong: none.
4. **Fallback: a static shared Testcontainers container if assembly-fixture injection failed.**
   - Not needed: the assembly fixture worked.
   - Cost if wrong: none.
5. **Startup fails with a clear error when `Database:ConnectionString` is empty.**
   - Cost if wrong: a few lines.
6. **A startup failure exits with code 1.**
   - Why: a failed migration must stop the container visibly.
   - Cost if wrong: none.
7. **Test method names follow the plan, not the `.editorconfig` `When_` prefix.**
   - Cost if wrong: renames, which `EnforceCodeStyleInBuild` would force.
8. **`SearchText.Normalize` maps İ→i explicitly before lowercasing.**
   - Why: the invariant culture leaves U+0130 unchanged.
   - Cost if wrong: none.
9. **Slugs are unique across both languages, for products and categories.**
   - Why: lookups match `slug_az OR slug_en`.
   - Cost if wrong: this is stricter than the spec's "per language".
10. **An unknown productId throws not-found before any validation.**
    - Why: Plan 2 maps it to 404.
11. **The fallback-slug test asserts `Equal("product")`.**
12. **The dev Postgres is on host port 5433.**
    - Why: a local Windows Postgres service occupies 5432.
    - Cost if wrong: one port number.
13. **The final fix wave covered the apostrophe-search bug plus 8 small items, CLAUDE.md and the spec's cart body shape.**
    - Cost if wrong: a slightly larger diff.
14. **The CI NuGet cache lines stay (`cache: true`, `cache-dependency-path: backend/**/*.csproj`).**
    - Unverified, because the repo has no remote yet.
    - Cost if wrong: the first CI run fails at `actions/setup-dotnet`. Remove those two lines, or commit lock files.

## Deferred items, by plan

### Plan 2 (admin API)

**Error handling and robustness:**
- Map `ProductValidationException` and `CategoryValidationException` to ValidationProblemDetails.
- Map Postgres unique violations (`23505`, e.g. concurrent slug or externalRef saves) to 409 or 400. Today they return 500.
- Admin request DTOs must reject null variant elements before `SaveProductValidator` sees them.

**Keeping `search_text` correct:**
- `search_text` contains category and parent-category names. Renaming, re-parenting or deleting a category must rebuild `search_text` for every affected product.

**Tests to add:**
- Category tests: the slug_az suffix and the 100-character limit.
- Slug tests: ı and ğ, `Slug.From(null)`, and re-trim after truncation.
- Category counts exclude inactive products.
- Multi-variant catalog fixtures: priceAsc uses the default variant rather than the cheapest, onSale is true when any variant is on sale, and the max discount is correct.

### Plan 3 (storefront)

**Regression tests added in Plan 3:**
- Catalog: `sort=name`, `lang=en`, the audience slug_az path, and sibling order in the category tree.
- Product detail: excludes inactive categories, and variant `sort_order` is actually applied.
- Cart: merged lines keep the position of their first occurrence.
- SEO: EN alternates, no `lastmod` on non-product entries, and inactive categories excluded.

**Possible contract change:**
- `CartLineResultModel` has no `ColorHex`. Add it if the cart drawer shows a colour swatch.

### Plan 5 (import, deploy)

**Deployment:**
- Kestrel listens on `localhost:5080`; override it inside the container.
- Set a Docker restart policy, because startup exits 1 when the database isn't ready.
- Add a test for startup failing on a bad migration.

**Sitemap:**
- Cap it at 50,000 URLs (about 25,000 pages) and consider caching.

**Importer:**
- Decide whether it honours `isActive`, the flags and `isDefault` from `dev-catalog.json`, or decides "active" from completeness instead.
- Existing `search_text` rows have no backfill. Re-import or rebuild after any change to the normalization rules.

### Any time (small)

**Tests to add:**
- A midpoint rounding row in the Price tests (200, 199 → 1).
- `DevSeedTests` checks only counts and search. Add a default variant, shade, or stock assertion.

**Cleanup:**
- Remove the unused `BestSecret.Common` references in `Audiences.Implementation` and `Settings.Implementation`.
- Remove the stray `_ = factory.Services` lines in the tests.
- The seeded category `sort_order` is flat (1–10), while the POC numbers it per parent.
- The banner test assumes no banners are seeded.
- The settings 404 path is untested.

### Fine as-is (reviewed, no action)

- The discount is computed in both SQL and C#; both round the same way.
- `Enum.TryParse` accepts numeric sort values.
- A dev seed that crashes partway is recovered with `docker compose -f deploy/docker-compose.dev.yml down -v`.
- Duplicate nameAz/nameEn validation messages.
- A filtered `dotnet test` exits with code 8 when another test project matches no tests.

## Plan 5 deployment

Configure forwarded headers from the trusted Caddy proxy before rate limiting and authentication. Verify login limits use the client IP and generated URLs use the public HTTPS scheme.
