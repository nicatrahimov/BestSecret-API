# Plan 1 — Backend Foundation + Public API Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** A .NET 10 backend laid out like `C:\Projects\derived-data-report-api`. It applies the PostgreSQL schema with DbUp, serves every public `api/v1` endpoint plus `/sitemap.xml` and `/robots.txt`, seeds the POC catalog in Development, and runs its tests in GitHub Actions.

**Architecture:** The layout follows the reference project.
- Each feature is a contracts project plus an `.Implementation` project.
- Dapper runs raw SQL on Npgsql.
- `Startup` + `ServiceRegistrator` set up the API.
- Integration tests use `WebApplicationFactory` against a real Postgres in Testcontainers, with a fresh database per test class.

**Tech Stack:** .NET 10 (SDK 10.0.401 installed), ASP.NET Core controllers, Dapper, Npgsql, dbup-postgresql, NLog, Scalar, xUnit v3, Testcontainers.PostgreSql, PostgreSQL 18.

**Spec:** `docs/superpowers/specs/2026-12-20-best-secret-platform-design.md`. Sections 7.1–7.4, 8 and 12 apply here. Roadmap: `docs/superpowers/plans/2026-12-20-best-secret-roadmap.md`.

**Reference project (read-only, never modify):** `C:\Projects\derived-data-report-api`. Copy its patterns from these files:
- `src/DerivedData.Reports.Implementation/Queries/GetReportsByFeatureIdQuery.cs`
- `src/DerivedData.Sql.Implementation/Queries/DerivedDataQuery.cs`
- `src/DerivedData.Configuration.Implementation/*`
- `src/DerivedData.Logging.Implementation/*`
- `src/DerivedDataReports.Api/{Program,Startup,ServiceRegistrator}.cs`

## Global Constraints

- **Commits:** every commit is a single title line, `git commit -m "<title>"`, with no body and no `Co-Authored-By` or any other attribution (user's global rule).
- **Build settings:** `Directory.Build.props` sets `net10.0`, `ImplicitUsings`, `Nullable` and `TreatWarningsAsErrors=true`. The build must have zero warnings.
- **Package versions** are managed centrally in `Directory.Packages.props`.
  - Where the reference project already uses a package (Dapper 2.1.79, Npgsql 10.0.3, NLog.Web.AspNetCore 5.5.0, Scalar.AspNetCore 2.14.14, Microsoft.AspNetCore.OpenApi 10.0.8, Microsoft.Extensions.* 10.0.8), use its version.
  - Use the latest stable version for: dbup-postgresql, xunit.v3, Microsoft.AspNetCore.Mvc.Testing 10.0.x, Testcontainers.PostgreSql, Microsoft.NET.Test.Sdk.
- **`.editorconfig`:** copy `C:\Projects\derived-data-report-api\.editorconfig` byte for byte.
- **Contracts:**
  - Live in `BestSecret.<Feature>`. They contain only interfaces, `sealed record` models, enums and exceptions, and reference no packages.
  - Implementations are `internal sealed` and registered in `DependencyInjection.AddBestSecret<Feature>()`.
  - Query interfaces expose `QueryAsync`; command interfaces expose `ExecuteAsync`.
  - Collections are `ImmutableList<T>`.
- **SQL:**
  - Raw string literals (`"""`) inside the class.
  - `snake_case` identifiers.
  - Every selected column is aliased to the record parameter name in PascalCase, in constructor order (e.g. `p.name_az AS "NameAz"`), so Dapper's constructor mapping always matches.
- **Ids:** `uuid`, generated in C# with `Guid.CreateVersion7()`.
- **API conventions:**
  - Routes are explicit on each action: `api/v1/...`.
  - JSON is camelCase, with enums as camelCase strings.
  - Errors are `ProblemDetails`.
  - No endpoint requires authentication in Plan 1. Admin authorization arrives in Plan 2.
- **Secrets:**
  - No connection string with a password in `appsettings.json`.
  - The dev password `bestsecret_dev` is allowed only in `appsettings.Development.json` and `deploy/docker-compose.dev.yml`.
- **Do not copy from the reference:** Windows-service hosting, IdentityServer/static-token auth, file logging.
- **Business rules:** spec §8.
  - Refinement agreed with spec §7.7: rule 3 (≥ 1 category and ≥ 1 audience, both names) applies to **active** products.
  - An inactive product may be a draft: one name, no categories or audiences.

## Review Focus

1. **Searching with Azerbaijani letters, capitals and accents.** `ƏTİR`, `etir`, `ətir`, `althair` and `Althaïr` must all match the same products. Test in Task 3 (normalizer) and Task 7 (endpoint).
2. **Bad catalog query strings.** `page=0`, `pageSize=1000`, `sort=banana` or an unknown audience/category slug must not produce a 500. Page is clamped to ≥ 1, page size to 1–60, an unknown sort falls back to `recommended`, and an unknown slug returns an empty page. Test in Task 7.
3. **Product URLs.** The URL may contain uppercase letters, the slug may be from either language, and the product may be inactive.
   - An AZ or EN slug finds the product, case-insensitively.
   - An inactive or unknown product returns 404.
   - Test in Task 8.
4. **Odd carts.** Edge cases:
   - The same variant twice is merged; the quantity is summed and capped at 99.
   - An unknown GUID gets status `notFound`, with no 500.
   - Quantity 0 or 100, an empty list, or more than 100 lines returns 400.
   - Test in Task 9.
5. **Names that make an empty slug.** A name like `"!!!"` or emoji only must still give a valid, unique slug (fallback `product` / `category`). A rename must not change an existing slug, because shared links must keep working. Test in Task 3 and Task 5.

---

## File structure

```
BestSecret/
  .gitignore  .gitattributes  CLAUDE.md
  .github/workflows/backend.yml
  deploy/docker-compose.dev.yml
  backend/
    BestSecret.slnx  Directory.Build.props  Directory.Packages.props  .editorconfig
    src/
      BestSecret.Api/                     Program.cs Startup.cs ServiceRegistrator.cs nlog.config appsettings*.json
        Features/Health/HealthController.cs
        Features/Audiences/AudiencesController.cs
        Features/Categories/CategoriesController.cs
        Features/Products/ProductsController.cs   Features/Products/Requests/GetProductsRequest.cs
        Features/Cart/CartController.cs           Features/Cart/Requests/ValidateCartRequest.cs
        Features/Store/StoreController.cs         (settings + banners)
        Features/Seo/SeoController.cs             Features/Seo/SitemapBuilder.cs
        HostedServices/DatabaseMigrationHostedService.cs
        DevSeed/DevCatalogSeeder.cs  DevSeed/dev-catalog.json
      BestSecret.Configuration/ + .Implementation/
      BestSecret.Logging/ + .Implementation/
      BestSecret.Sql/ + .Implementation/      (Migrations/*.sql embedded)
      BestSecret.Common/                       (pure static helpers: Text/, Pricing/)
      BestSecret.Audiences/ + .Implementation/
      BestSecret.Categories/ + .Implementation/
      BestSecret.Products/ + .Implementation/
      BestSecret.Settings/ + .Implementation/
    tests/
      BestSecret.Common.Tests/
      BestSecret.Api.IntegrationTests/        Infrastructure/{PostgresContainerFixture,BestSecretApiFactory,TestCatalog}.cs
```

`BestSecret.Common` is the one project with no `.Implementation` pair, and the one deviation from the reference. It holds only pure static functions (slug, search text, pricing) that several features share. Solution folders: `/Applications/`, `/Features/<Name>/`, `/Infrastructure/<Name>/` (Common goes under `/Infrastructure/Common/`), `/Tests/`.

---

### Task 1: Repository skeleton, API host, health endpoint, test harness, CI

**Files:**
- Create: everything in the tree above except the feature projects, Sql, and the files of Tasks 2–12
- Create: `BestSecret.Configuration` (+ `.Implementation`) and `BestSecret.Logging` (+ `.Implementation`)
- Test: `tests/BestSecret.Api.IntegrationTests/HealthTests.cs`

**Interfaces:**
- Produces:
  - `IBestSecretConfiguration { GlobalConfiguration Global { get; } }`
  - `GlobalConfiguration(DatabaseConfiguration Database, SiteConfiguration Site, ApiConfiguration Api)`
  - `DatabaseConfiguration(string ConnectionString)`, `SiteConfiguration(Uri BaseUrl)`, `ApiConfiguration(bool DocsEnabled)`
  - `services.AddBestSecretConfiguration()` (the reference's provider pattern, binding the root `IConfiguration`)
  - `IBestSecretLogger` (same members as `IDerivedDataLogger`), `services.AddBestSecretLogger()`
  - `public partial class Program;` (for `WebApplicationFactory<Program>`)
  - Test infrastructure for every later task:
    - `PostgresContainerFixture`: an xUnit v3 assembly fixture that starts one `postgres:18-alpine` container per test run.
    - `BestSecretApiFactory : WebApplicationFactory<Program>, IAsyncLifetime`:
      - `InitializeAsync` runs `CREATE DATABASE "t_<guid-n>"` on the shared container and sets `Database:ConnectionString` to it via `UseSetting`.
      - Sets environment `Testing` and `Site:BaseUrl=https://bestsecret.test`.
      - Exposes `string ConnectionString`.
    - Test classes use `IClassFixture<BestSecretApiFactory>`.

- [ ] **Step 1: Create the repo files.**
  - `.gitignore`: bin, obj, .vs, .idea, *.user, TestResults, node_modules, dist, .angular, `deploy/.env`.
  - `.gitattributes`: `* text=auto eol=lf`, `*.sln* text eol=crlf`.
  - `CLAUDE.md` with these sections:
    - **Commits:** the single-line rule from Global Constraints, verbatim.
    - **Layout:** the repo tree, plus "backend mirrors derived-data-report-api; see spec §7.1".
    - **Commands:** dev DB up, `dotnet build backend/BestSecret.slnx`, `dotnet test backend/BestSecret.slnx`.
    - **Rules:** a short version of the Global Constraints.
    - **Docs:** links to the spec and the roadmap.
  - `deploy/docker-compose.dev.yml`: service `postgres`, image `postgres:18-alpine`, port `5432:5432`, `POSTGRES_DB=bestsecret`, `POSTGRES_USER=bestsecret`, `POSTGRES_PASSWORD=bestsecret_dev`, named volume `pgdata-dev`.
- [ ] **Step 2: Create the solution.**
  - Create `backend/BestSecret.slnx`, `Directory.Build.props`, `Directory.Packages.props` and `.editorconfig` (copied).
  - Create the Configuration and Logging projects and `BestSecret.Api`, mirroring the reference, minus the Windows service and file targets.
  - `nlog.config` has one async Console target, minimum level Info, with `Microsoft.*` below Warning dropped.
  - Configuration:
    - `appsettings.json`: `Site.BaseUrl=https://bestsecret.az`, `Api.DocsEnabled=false`, `Database.ConnectionString=""`, Kestrel `http://localhost:5080`.
    - `appsettings.Development.json`: `Api.DocsEnabled=true` and `Host=localhost;Port=5432;Database=bestsecret;Username=bestsecret;Password=bestsecret_dev`.
  - Startup:
    - `ServiceRegistrator.AddInternalServices()` calls `AddProblemDetails()`.
    - It also calls `AddControllers().AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase)))`.
    - It registers OpenAPI + Scalar, mapped only when `Api.DocsEnabled`.
- [ ] **Step 3: Write the failing test.**

```csharp
public sealed class HealthTests(BestSecretApiFactory factory) : IClassFixture<BestSecretApiFactory>
{
    [Fact]
    public async Task Health_returns_200_with_status_ok()
    {
        var response = await factory.CreateClient().GetAsync("/api/health");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("ok", (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("status").GetString());
    }
}
```

- [ ] **Step 4: Run** `dotnet test backend/BestSecret.slnx --filter HealthTests`. Expected: FAIL (404).
- [ ] **Step 5: Implement `HealthController.Get()`** on `GET api/health`, returning `Ok(new { status = "ok" })`. Task 2 adds the database check.
- [ ] **Step 6: Run** the same command. Expected: PASS, and the build has 0 warnings.
- [ ] **Step 7: Add CI.** Create `.github/workflows/backend.yml`:
  - Runs on push and pull_request, on `ubuntu-latest`.
  - Uses `actions/setup-dotnet` with `10.0.x`.
  - Runs `dotnet build backend/BestSecret.slnx -warnaserror`, then `dotnet test backend/BestSecret.slnx --no-build`.
- [ ] **Step 8: Commit.** `git add -A && git commit -m "Add backend skeleton, health endpoint, test harness and CI"`

### Task 2: Sql infrastructure, DbUp migrations, schema

**Files:**
- Create: `BestSecret.Sql/{Queries,Commands,Transactions,Migrations}/*.cs`, `BestSecret.Sql.Implementation/**`, `Migrations/0001_initial_schema.sql`, `Migrations/0002_seed_reference_data.sql` (both `EmbeddedResource`)
- Create: `BestSecret.Api/HostedServices/DatabaseMigrationHostedService.cs`
- Modify: `HealthController` (DB check), `Startup`
- Test: `tests/BestSecret.Api.IntegrationTests/MigrationTests.cs`

**Interfaces:**
- Produces:
  - `IBestSecretQuery<T> { Task<ImmutableList<T>> QueryAsync(string sql, object? parameters = null); }`
  - `IBestSecretSingleOrDefaultQuery<T> { Task<T?> QueryAsync(string sql, object? parameters = null); }`
  - `IBestSecretCommand { Task<int> ExecuteAsync(string sql, object? parameters = null); }`. It returns the number of affected rows; this differs from the reference's `bool` because callers need the count.
  - `IBestSecretTransactionFactory { Task<IBestSecretTransaction> BeginAsync(); }`
  - `IBestSecretTransaction : IAsyncDisposable { Task<ImmutableList<T>> QueryAsync<T>(string sql, object? p = null); Task<T?> QuerySingleOrDefaultAsync<T>(string sql, object? p = null); Task<int> ExecuteAsync(string sql, object? p = null); Task CommitAsync(); }`. It holds one open `NpgsqlConnection` and `NpgsqlTransaction`; disposing without commit rolls back.
  - `IDatabaseMigrator { void Migrate(); }`. It throws `InvalidOperationException` with the DbUp error when a script fails.
  - `services.AddBestSecretSql()` registers a singleton `NpgsqlDataSource` built from `Database.ConnectionString`; queries and commands open connections from it.
  - The schema below.

- [ ] **Step 1: Write the failing tests.**

```csharp
[Fact] public async Task Migrations_create_all_tables()      // query information_schema.tables via Npgsql on factory.ConnectionString
// Assert.Equal(["admin_users","audiences","banners","categories","product_audiences","product_categories",
//               "product_images","product_variants","products","schemaversions","store_settings"], tables sorted)
[Fact] public async Task Reference_data_is_seeded()
// audiences: codes men, women, kids with sort_order 1,2,3; store_settings row id 1 with whatsapp_number "994703408434", currency_code "AZN"
[Fact] public async Task Sale_price_not_below_price_is_rejected_by_database()
// inserting a variant with price 100, sale_price 100 throws PostgresException with SqlState "23514"
[Fact] public async Task Health_reports_database_ok()   // GET /api/health → 200 {"status":"ok","database":"ok"}
```

- [ ] **Step 2: Run** `dotnet test --filter MigrationTests`. Expected: FAIL (tables missing).
- [ ] **Step 3: Write `0001_initial_schema.sql`.** The exact schema, from spec §7.3:

```sql
CREATE EXTENSION IF NOT EXISTS pg_trgm;
CREATE TABLE categories (
  id uuid PRIMARY KEY, parent_id uuid NULL REFERENCES categories(id) ON DELETE SET NULL,
  sort_order int NOT NULL DEFAULT 0, name_az text NOT NULL, name_en text NOT NULL,
  slug_az text NOT NULL UNIQUE, slug_en text NOT NULL UNIQUE, image_key text NULL,
  is_active boolean NOT NULL DEFAULT true,
  created_at timestamptz NOT NULL DEFAULT now(), updated_at timestamptz NOT NULL DEFAULT now());
CREATE INDEX ix_categories_parent ON categories (parent_id, sort_order);
CREATE TABLE audiences (
  id uuid PRIMARY KEY, code text NOT NULL UNIQUE CHECK (code IN ('men','women','kids')),
  sort_order int NOT NULL, name_az text NOT NULL, name_en text NOT NULL,
  slug_az text NOT NULL UNIQUE, slug_en text NOT NULL UNIQUE,
  tagline_az text NULL, tagline_en text NULL, image_key text NULL,
  created_at timestamptz NOT NULL DEFAULT now(), updated_at timestamptz NOT NULL DEFAULT now());
CREATE TABLE products (
  id uuid PRIMARY KEY, brand text NOT NULL, name_az text NOT NULL DEFAULT '', name_en text NOT NULL DEFAULT '',
  slug_az text NOT NULL UNIQUE, slug_en text NOT NULL UNIQUE,
  description_az text NULL, description_en text NULL,
  is_active boolean NOT NULL DEFAULT false, is_featured boolean NOT NULL DEFAULT false,
  is_best_seller boolean NOT NULL DEFAULT false, is_new boolean NOT NULL DEFAULT false,
  sort_order int NOT NULL DEFAULT 0, search_text text NOT NULL DEFAULT '', external_ref text NULL,
  created_at timestamptz NOT NULL DEFAULT now(), updated_at timestamptz NOT NULL DEFAULT now());
CREATE UNIQUE INDEX ux_products_external_ref ON products (external_ref) WHERE external_ref IS NOT NULL;
CREATE INDEX ix_products_search ON products USING gin (search_text gin_trgm_ops);
CREATE TABLE product_variants (
  id uuid PRIMARY KEY, product_id uuid NOT NULL REFERENCES products(id) ON DELETE CASCADE,
  sort_order int NOT NULL DEFAULT 0, volume text NULL, color_az text NULL, color_en text NULL,
  color_code text NULL, color_hex text NULL CHECK (color_hex IS NULL OR color_hex ~ '^#[0-9a-fA-F]{6}$'),
  price numeric(10,2) NOT NULL CHECK (price > 0), sale_price numeric(10,2) NULL,
  in_stock boolean NOT NULL DEFAULT true, is_default boolean NOT NULL DEFAULT false,
  created_at timestamptz NOT NULL DEFAULT now(), updated_at timestamptz NOT NULL DEFAULT now(),
  CONSTRAINT ck_variant_sale CHECK (sale_price IS NULL OR (sale_price >= 0 AND sale_price < price)));
CREATE UNIQUE INDEX ux_variants_one_default ON product_variants (product_id) WHERE is_default;
CREATE INDEX ix_variants_product ON product_variants (product_id, sort_order);
CREATE TABLE product_images (
  id uuid PRIMARY KEY, product_id uuid NOT NULL REFERENCES products(id) ON DELETE CASCADE,
  sort_order int NOT NULL DEFAULT 0, file_key text NOT NULL, alt_az text NULL, alt_en text NULL,
  width int NOT NULL, height int NOT NULL, created_at timestamptz NOT NULL DEFAULT now());
CREATE INDEX ix_images_product ON product_images (product_id, sort_order);
CREATE TABLE product_categories (
  product_id uuid NOT NULL REFERENCES products(id) ON DELETE CASCADE,
  category_id uuid NOT NULL REFERENCES categories(id) ON DELETE CASCADE, PRIMARY KEY (product_id, category_id));
CREATE INDEX ix_product_categories_category ON product_categories (category_id);
CREATE TABLE product_audiences (
  product_id uuid NOT NULL REFERENCES products(id) ON DELETE CASCADE,
  audience_id uuid NOT NULL REFERENCES audiences(id) ON DELETE CASCADE, PRIMARY KEY (product_id, audience_id));
CREATE INDEX ix_product_audiences_audience ON product_audiences (audience_id);
CREATE TABLE store_settings (
  id smallint PRIMARY KEY CHECK (id = 1), whatsapp_number text NOT NULL CHECK (whatsapp_number ~ '^[0-9]{8,15}$'),
  phone_display text NULL, email text NULL, address_az text NULL, address_en text NULL,
  instagram_url text NULL, facebook_url text NULL, tiktok_url text NULL,
  currency_code text NOT NULL DEFAULT 'AZN', updated_at timestamptz NOT NULL DEFAULT now());
CREATE TABLE banners (
  id uuid PRIMARY KEY, sort_order int NOT NULL DEFAULT 0, is_active boolean NOT NULL DEFAULT true,
  title_az text NULL, title_en text NULL, subtitle_az text NULL, subtitle_en text NULL,
  button_text_az text NULL, button_text_en text NULL, link_url text NULL, image_key text NULL,
  created_at timestamptz NOT NULL DEFAULT now(), updated_at timestamptz NOT NULL DEFAULT now());
CREATE TABLE admin_users (
  id uuid PRIMARY KEY, username text NOT NULL, password_hash text NOT NULL,
  created_at timestamptz NOT NULL DEFAULT now(), last_login_at timestamptz NULL);
CREATE UNIQUE INDEX ux_admin_users_username ON admin_users (lower(username));
```

- [ ] **Step 4: Write `0002_seed_reference_data.sql`.**
  - Audiences, inserted with `gen_random_uuid()`:

    | code | sort_order | Azerbaijani | English |
    |---|---|---|---|
    | `men` | 1 | `Kişilər` / `kisiler` | `Men` / `men` |
    | `women` | 2 | `Qadınlar` / `qadinlar` | `Women` / `women` |
    | `kids` | 3 | `Uşaqlar` / `usaqlar` | `Kids` / `kids` |

  - `store_settings`: `(1, '994703408434', '+994 70 340 84 34', 'AZN')`.
- [ ] **Step 5: Implement the Sql projects and wire up migrations.**
  - Implement the Sql contracts and implementations, plus `DatabaseMigrator`: `DeployChanges.To.PostgresqlDatabase(cs).WithScriptsEmbeddedInAssembly(typeof(DatabaseMigrator).Assembly).WithTransactionPerScript().LogToConsole().Build().PerformUpgrade()`.
  - Add `DatabaseMigrationHostedService`, registered before any other hosted service. Its `StartAsync` calls `Migrate()`, so a failure stops the host before it serves requests.
  - Health runs `SELECT 1`. It returns 503 `{"status":"degraded","database":"unavailable"}` on failure, and `{"status":"ok","database":"ok"}` otherwise.
- [ ] **Step 6: Run** `dotnet test backend/BestSecret.slnx`. Expected: all PASS.
- [ ] **Step 7: Commit.** `git commit -m "Add Sql infrastructure, DbUp migrations and initial schema"` (stage the paths above).

### Task 3: Common text and pricing helpers

**Files:**
- Create: `BestSecret.Common/Text/SearchText.cs`, `Text/Slug.cs`, `Pricing/Price.cs`
- Test: `tests/BestSecret.Common.Tests/{SearchTextTests,SlugTests,PriceTests}.cs`

**Interfaces:**
- Produces:
  - `static string SearchText.Normalize(string? text)`:
    1. Lowercase invariant.
    2. Map `ə→e`, `ı→i`, `ö→o`, `ü→u`, `ş→s`, `ç→c`, `ğ→g`.
    3. Decompose to FormD and drop `NonSpacingMark`.
    4. Collapse whitespace, then trim.
  - `static string SearchText.Build(params IEnumerable<string?> parts)`: normalizes and space-joins the non-empty parts.
  - `static ImmutableList<string> SearchText.Tokens(string? query)`: the normalized query split on whitespace, with empties removed.
  - `static string Slug.From(string? text, string fallback)`:
    1. Remove the apostrophes `'` and `’`.
    2. Run `SearchText.Normalize`.
    3. Replace every run of characters outside `[a-z0-9]` with `-`.
    4. Trim `-`.
    5. Truncate to 80 characters (re-trim `-`).
    6. If the result is empty, use `fallback`.
  - `static string Slug.MakeUnique(string slug, IReadOnlySet<string> taken)`: returns `slug`, or `slug-2`, `slug-3`, … (the first one not taken).
  - `static decimal Price.Effective(decimal price, decimal? salePrice)`
  - `static int Price.DiscountPercent(decimal price, decimal? salePrice)`:
    - Returns 0 when the sale price is null, ≥ price, or < 0.
    - Otherwise `(int)Math.Round((1 - sale / price) * 100, MidpointRounding.AwayFromZero)`.

- [ ] **Step 1: Write the failing tests** (`[Theory]` rows):

```csharp
// SearchText.Normalize
("ƏTİR", "etir"), ("Ətirlər", "etirler"), ("Althaïr", "althair"), ("Kérastase", "kerastase"),
("  Dəriyə   qulluq ", "deriye qulluq"), (null, "")
// SearchText.Tokens("  Dior  SAUVAGE ") == ["dior", "sauvage"]
// Slug.From
("Kişi ətirləri", "x", "kisi-etirleri"), ("L’Occitane Shea Butter", "x", "loccitane-shea-butter"),
("Parfums de Marly Althaïr", "x", "parfums-de-marly-althair"), ("!!!", "product", "product"), ("🌸🌸", "category", "category")
// Slug.From(new string('a', 100), "x").Length == 80
// Slug.MakeUnique("dior", {}) == "dior"; ("dior", {"dior"}) == "dior-2"; ("dior", {"dior","dior-2"}) == "dior-3"
// Price.DiscountPercent: (250,199)→20, (310,265)→15, (100,null)→0, (100,100)→0, (100,120)→0, (100,0)→100, (3,2)→33
// Price.Effective: (250,199)→199, (100,null)→100
```

- [ ] **Step 2: Run** `dotnet test --filter "FullyQualifiedName~BestSecret.Common.Tests"`. Expected: FAIL (types missing).
- [ ] **Step 3: Implement** the signatures above.
- [ ] **Step 4: Run** again. Expected: PASS.
- [ ] **Step 5: Commit.** `git commit -m "Add slug, search text and pricing helpers"`

### Task 4: Categories — create command

**Files:**
- Create: `BestSecret.Categories/{Commands/ICreateCategoryCommand.cs, Models/CreateCategoryModel.cs, Exceptions/CategoryValidationException.cs}`, `BestSecret.Categories.Implementation/{Commands/CreateCategoryCommand.cs, DependencyInjection.cs}`
- Create: `tests/BestSecret.Api.IntegrationTests/Infrastructure/TestCatalog.cs`
- Test: `tests/BestSecret.Api.IntegrationTests/Categories/CreateCategoryTests.cs`

**Interfaces:**
- Produces:
  - `CreateCategoryModel(Guid? ParentId, string NameAz, string NameEn, int SortOrder, bool IsActive)`
  - `ICreateCategoryCommand.ExecuteAsync(CreateCategoryModel model) → Task<Guid>`
  - `CategoryValidationException(IReadOnlyDictionary<string, string[]> Errors)`. Keys are camelCase property names; this is the same shape Plan 2 maps to `ValidationProblemDetails`.
  - `services.AddBestSecretCategories()`
  - Test helper `TestCatalog(BestSecretApiFactory f)` with `Task<Guid> CategoryAsync(string nameEn, Guid? parentId = null, bool active = true)`. It uses `nameEn` for both names, resolving the command from a DI scope.
- Rules:
  - Both names required, ≤ 100 characters.
  - The parent must exist and must itself be top level (depth ≤ 2).
  - Slugs are `Slug.From(name, "category")`, made unique per language against existing `categories.slug_*`.

- [ ] **Step 1: Write the failing tests.**
  - `Creates_category_with_transliterated_slugs`: `("Kişi ətirləri","Men's perfume")` gives slug_az `kisi-etirleri` and slug_en `mens-perfume`.
  - `Duplicate_name_gets_numbered_slug`: the second "Perfumes" gets slug_en `perfumes-2`.
  - `Third_level_is_rejected`: a child of a child throws `CategoryValidationException` with key `parentId`.
  - `Unknown_parent_is_rejected`: also key `parentId`.
  - `Blank_name_is_rejected`: key `nameAz`.
- [ ] **Step 2: Run** `dotnet test --filter CreateCategoryTests`. Expected: FAIL.
- [ ] **Step 3: Implement `CreateCategoryCommand`.** It loads taken slugs with `SELECT slug_az, slug_en FROM categories WHERE slug_az LIKE @p || '%' OR slug_en LIKE @q || '%'`, then inserts.
- [ ] **Step 4: Run.** Expected: PASS.
- [ ] **Step 5: Commit.** `git commit -m "Add create category command"`

### Task 5: Products — save command (create and update)

**Files:**
- Create: `BestSecret.Products/{Commands/ISaveProductCommand.cs, Models/SaveProductModel.cs, Models/SaveVariantModel.cs, Exceptions/ProductNotFoundException.cs, Exceptions/ProductValidationException.cs}`
- Create: `BestSecret.Products.Implementation/{Commands/SaveProductCommand.cs, Commands/SaveProductValidator.cs, DependencyInjection.cs}`
- Modify: `TestCatalog` (add `ProductAsync`)
- Test: `tests/BestSecret.Api.IntegrationTests/Products/SaveProductTests.cs`

**Interfaces:**
- Consumes: `IBestSecretTransactionFactory`, `Slug`, `SearchText`.
- Produces:
  - `SaveVariantModel(Guid? Id, string? Volume, string? ColorAz, string? ColorEn, string? ColorCode, string? ColorHex, decimal Price, decimal? SalePrice, bool InStock, bool IsDefault)`
  - `SaveProductModel(string Brand, string NameAz, string NameEn, string? SlugAz, string? SlugEn, string? DescriptionAz, string? DescriptionEn, bool IsActive, bool IsFeatured, bool IsBestSeller, bool IsNew, int SortOrder, string? ExternalRef, ImmutableList<Guid> CategoryIds, ImmutableList<Guid> AudienceIds, ImmutableList<SaveVariantModel> Variants)`
  - `ISaveProductCommand.ExecuteAsync(Guid? productId, SaveProductModel model) → Task<Guid>`. A null `productId` creates a product. An unknown id throws `ProductNotFoundException`.
  - `ProductValidationException(IReadOnlyDictionary<string, string[]> Errors)`. Keys look like `brand`, `nameEn`, `categoryIds`, `variants[1].salePrice`, `slugAz`, `externalRef`.
  - Test helper `TestCatalog.ProductAsync(string brand, string nameEn, Guid categoryId, string audienceCode = "women", decimal price = 100, decimal? sale = null, bool active = true, bool inStock = true, params SaveVariantModel[] extraVariants) → Task<Guid>`
- Validation (all errors collected, then thrown once):
  - Brand is required, ≤ 100 characters.
  - At least one of the two names is non-blank; names are ≤ 200 characters.
  - If `IsActive`, both names, ≥ 1 category and ≥ 1 audience are required.
  - Variants: 1–50.
  - Price: > 0, ≤ 99,999,999.99, at most 2 decimals.
  - Sale price: null, or 0 ≤ sale < price, at most 2 decimals.
  - `ColorHex` matches `^#[0-9a-fA-F]{6}$`.
  - At most one `IsDefault`. With none set, the first variant becomes the default.
  - Unknown category or audience ids are rejected.
  - An explicit slug (after `Slug.From(x, "product")`) already used by another product is rejected.
  - An `ExternalRef` already used by another product is rejected.
- Behaviour, in one transaction:
  - **Slugs:**
    - On create, a missing slug is generated from that language's name, falling back to the other name, then the brand, and made unique.
    - On update, a null slug keeps the stored slug.
  - **Variants** are upserted by `Id`. Variants missing from the list are deleted. Existing variant ids stay stable, so carts in buyers' browsers keep working.
  - **Defaults:** clear all `is_default` first, then set the new default. This avoids the partial unique index.
  - **Links:** category and audience links are replaced.
  - **Search text:** `search_text = SearchText.Build(brand, names, each variant's volume/colors/code, each linked category's names and its parent's names)`.
  - `updated_at = now()`.

- [ ] **Step 1: Write the failing tests.**
  - `Create_stores_product_variants_and_links_and_returns_id`: read the product back with SQL and assert:
    - 2 variants, with exactly one default.
    - 1 category link, 1 audience link.
    - `search_text` contains `"perfumes"` (the category) and `"100 ml"`.
  - `Missing_slug_is_generated_from_name_and_made_unique`: two products named "Sauvage" get `sauvage` and `sauvage-2`.
  - `Update_keeps_slug_and_variant_ids_when_renamed`:
    - Rename to "Sauvage Elixir" with the same variant ids.
    - `slug_en` is still `sauvage`, and the variant ids are unchanged.
    - A variant left out of the list is deleted.
  - `Sale_price_equal_to_price_is_rejected`: key `variants[0].salePrice`.
  - `Active_product_without_category_is_rejected`: key `categoryIds`. The same model with `IsActive=false` saves.
  - `Two_default_variants_are_rejected`: key `variants`.
  - `Taken_explicit_slug_is_rejected`: key `slugEn`.
  - `Unknown_product_id_throws_not_found`
  - `Failed_update_changes_nothing`: update an existing product with a new name plus an unknown category id. It throws `ProductValidationException`, and reading the product back shows the original name, variants and links.
  - `Name_with_only_symbols_gets_fallback_slug`: `"!!!"` gives slug_en `product`.
- [ ] **Step 2: Run** `dotnet test --filter SaveProductTests`. Expected: FAIL.
- [ ] **Step 3: Implement** `SaveProductValidator.Validate(SaveProductModel, existing ids/slugs) → IReadOnlyDictionary<string,string[]>` and `SaveProductCommand`, following the behaviour above.
- [ ] **Step 4: Run.** Expected: PASS.
- [ ] **Step 5: Commit.** `git commit -m "Add product save command with variants and links"`

### Task 6: Public audiences and categories endpoints

**Files:**
- Create: `BestSecret.Audiences/{Models/AudienceModel.cs, Queries/IGetAudiencesQuery.cs}` + `.Implementation`
- Create: `BestSecret.Categories/{Models/CategoryNodeModel.cs, Queries/IGetActiveCategoryTreeQuery.cs}` + implementation
- Create: `Api/Features/Audiences/AudiencesController.cs`, `Api/Features/Categories/CategoriesController.cs`
- Test: `tests/BestSecret.Api.IntegrationTests/Catalog/AudiencesAndCategoriesTests.cs`

**Interfaces:**
- Produces:
  - `AudienceModel(Guid Id, string Code, string NameAz, string NameEn, string SlugAz, string SlugEn, string? TaglineAz, string? TaglineEn, string? ImageKey, int ProductCount)`
  - `IGetAudiencesQuery.QueryAsync() → ImmutableList<AudienceModel>`, ordered by `sort_order`. `ProductCount` counts active products.
  - `CategoryNodeModel(Guid Id, string NameAz, string NameEn, string SlugAz, string SlugEn, string? ImageKey, int ProductCount, ImmutableList<CategoryNodeModel> Children)`
  - `IGetActiveCategoryTreeQuery.QueryAsync() → ImmutableList<CategoryNodeModel>`:
    - Active categories only; the children of an inactive parent are excluded.
    - Ordered by `sort_order`, then `name_en`.
    - `ProductCount` is the number of distinct active products linked to the node or to its children.
  - `GET api/v1/audiences`, `GET api/v1/categories`

- [ ] **Step 1: Write the failing tests.**
  - `Audiences_return_three_with_active_product_counts`:
    - Data: 2 active women products and 1 inactive women product.
    - Expected: women `productCount` 2, men 0, and order men, women, kids.
  - `Category_tree_nests_children_and_counts_distinct_products`:
    - Data: Makeup with a Lips child. Product A is linked to both Makeup and Lips; product B to Lips only.
    - Expected: Makeup count 2, Lips count 2, and Lips appears under `children`.
  - `Inactive_category_and_its_children_are_hidden`
- [ ] **Step 2: Run.** Expected: FAIL.
- [ ] **Step 3: Implement** the queries and controllers. The tree is built in C# from flat rows.
- [ ] **Step 4: Run.** Expected: PASS.
- [ ] **Step 5: Commit.** `git commit -m "Add public audiences and categories endpoints"`

### Task 7: Public catalog endpoint (search, filters, sort, paging)

**Files:**
- Create: `BestSecret.Products/{Models/CatalogFilterModel.cs, Models/CatalogSort.cs, Models/CatalogPageModel.cs, Models/CatalogItemModel.cs, Models/ProductVariantModel.cs, Queries/IGetCatalogPageQuery.cs}`, `Implementation/Queries/GetCatalogPageQuery.cs`
- Create: `Api/Features/Products/ProductsController.cs`, `Api/Features/Products/Requests/GetProductsRequest.cs`
- Test: `tests/BestSecret.Api.IntegrationTests/Catalog/CatalogTests.cs`

**Interfaces:**
- Produces:
  - `enum CatalogSort { Recommended, PriceAsc, PriceDesc, Name, Discount }`
  - `CatalogFilterModel(string? Audience, string? Category, string? Query, bool OnSale, bool Featured, bool BestSeller, bool IsNew, CatalogSort Sort, string Lang, int Page, int PageSize)`
  - `ProductVariantModel(Guid Id, string? Volume, string? ColorAz, string? ColorEn, string? ColorCode, string? ColorHex, decimal Price, decimal? SalePrice, int DiscountPercent, bool InStock, bool IsDefault)`
  - `CatalogItemModel(Guid Id, string SlugAz, string SlugEn, string Brand, string NameAz, string NameEn, string? ImageKey, bool IsFeatured, bool IsBestSeller, bool IsNew, bool InStock, int VariantCount, int MaxDiscountPercent, ProductVariantModel DefaultVariant)`
  - `CatalogPageModel(ImmutableList<CatalogItemModel> Items, int Page, int PageSize, int TotalCount)`
  - `GET api/v1/products?audience=&category=&q=&onSale=&featured=&bestSeller=&isNew=&sort=&lang=&page=&pageSize=`
- Rules:
  - **Active products only.**
  - **Lookups:**
    - `audience` matches an audience `code`, `slug_az` or `slug_en`.
    - `category` matches `slug_az` or `slug_en` and includes the category's children.
    - An unknown audience or category value gives an empty page.
  - **Search:** `q` → `SearchText.Tokens`; every token must match `search_text LIKE '%' || token || '%'`.
  - `onSale`: any variant is discounted (POC `maxPct > 0`).
  - `ImageKey`: the first image by `sort_order`.
  - `InStock`: any variant in stock.
  - **Sort:**
    - `recommended`: in stock desc, featured desc, best seller desc, new desc, `sort_order`, `lower(brand)`, `name_az`.
    - `priceAsc` / `priceDesc`: the default variant's effective price, then name.
    - `name`: `lower(brand)`, then `name_en` when `lang=en`, else `name_az`.
    - `discount`: max discount desc, then recommended.
  - **Request binding** (in the controller):
    - `page` < 1 → 1.
    - `pageSize`: default 24, clamped to 1–60.
    - `sort` is parsed case-insensitively; unknown values → `Recommended`.
    - `lang` other than `en` → `az`.
  - Discount fields are computed with `Price.DiscountPercent`.

- [ ] **Step 1: Write the failing tests.** The class fixture seeds 6 products across 2 audiences and 3 categories (one child), with a mix of sale, out-of-stock and inactive.
  - `Returns_only_active_products_with_total_count`
  - `Search_matches_without_azerbaijani_letters`: a product with category name `Ətirlər` is found by `q=etir`, `q=ƏTİR` and `q=ətir`.
  - `Search_requires_all_tokens`: `q=dior sauvage` finds 1; `q=dior xyz` finds 0.
  - `Category_filter_includes_subcategories`
  - `On_sale_returns_products_with_any_discounted_variant`
  - `Price_ascending_uses_default_variant_effective_price`: the first item's `defaultVariant` effective price is the lowest.
  - `Discount_sort_puts_highest_discount_first`
  - `Out_of_stock_products_come_last_in_recommended`
  - `Paging_returns_requested_slice`: `pageSize=2&page=2` gives 2 items, `page` 2, and the correct `totalCount`.
  - `Bad_query_values_do_not_fail` (Review Focus 2): `page=0&pageSize=1000&sort=banana` → 200, `page` 1, `pageSize` 60. `audience=aliens` → 200 with 0 items.
- [ ] **Step 2: Run.** Expected: FAIL.
- [ ] **Step 3: Implement `GetCatalogPageQuery`.**
  - Dynamic `WHERE` built from fixed SQL fragments, with every value as a Dapper parameter. Never put user input into the SQL text.
  - One count query, then one page query that `LIMIT`s and `OFFSET`s product ids.
  - Variants and first images are loaded for those ids in two follow-up queries.
- [ ] **Step 4: Run.** Expected: PASS.
- [ ] **Step 5: Commit.** `git commit -m "Add public catalog endpoint with search, filters, sort and paging"`

### Task 8: Product detail by slug

**Files:**
- Create: `BestSecret.Products/{Models/ProductDetailModel.cs, Models/ProductImageModel.cs, Models/ProductCategoryRefModel.cs, Queries/IGetProductBySlugQuery.cs}` + implementation
- Modify: `ProductsController`
- Test: `tests/BestSecret.Api.IntegrationTests/Catalog/ProductDetailTests.cs`

**Interfaces:**
- Produces:
  - `ProductImageModel(Guid Id, string FileKey, string? AltAz, string? AltEn, int Width, int Height)`
  - `ProductCategoryRefModel(Guid Id, string SlugAz, string SlugEn, string NameAz, string NameEn)` (active categories only)
  - `ProductDetailModel(Guid Id, string SlugAz, string SlugEn, string Brand, string NameAz, string NameEn, string? DescriptionAz, string? DescriptionEn, bool IsFeatured, bool IsBestSeller, bool IsNew, ImmutableList<ProductVariantModel> Variants, ImmutableList<ProductImageModel> Images, ImmutableList<ProductCategoryRefModel> Categories, ImmutableList<string> AudienceCodes)`
  - `IGetProductBySlugQuery.QueryAsync(string slug) → Task<ProductDetailModel?>`:
    - Matches `slug_az` or `slug_en` against `slug.ToLowerInvariant()`.
    - Active products only.
    - Variants and images are ordered by `sort_order`.
  - `GET api/v1/products/by-slug/{slug}` → 200, or `NotFound()` (ProblemDetails 404).

- [ ] **Step 1: Write the failing tests** (Review Focus 3):
  - `Finds_product_by_az_slug_and_by_en_slug`: both return the same `id`.
  - `Slug_lookup_is_case_insensitive`: `/by-slug/SAUVAGE` → 200.
  - `Inactive_product_returns_404`
  - `Unknown_slug_returns_404_problem_details`: content type `application/problem+json`.
  - `Detail_contains_ordered_variants_with_discounts`
- [ ] **Step 2: Run.** Expected: FAIL.
- [ ] **Step 3: Implement.**
- [ ] **Step 4: Run.** Expected: PASS.
- [ ] **Step 5: Commit.** `git commit -m "Add product detail by slug endpoint"`

### Task 9: Cart validation

**Files:**
- Create: `BestSecret.Products/{Models/CartLineModel.cs, Models/CartLineStatus.cs, Models/CartLineResultModel.cs, Models/CartValidationModel.cs, Queries/IValidateCartQuery.cs}` + implementation
- Create: `Api/Features/Cart/CartController.cs`, `Api/Features/Cart/Requests/ValidateCartRequest.cs`
- Test: `tests/BestSecret.Api.IntegrationTests/Cart/ValidateCartTests.cs`

**Interfaces:**
- Produces:
  - `CartLineModel(Guid VariantId, int Quantity)`
  - `enum CartLineStatus { Ok, OutOfStock, NotFound }`
  - `CartLineResultModel(Guid VariantId, int Quantity, CartLineStatus Status, Guid? ProductId, string? SlugAz, string? SlugEn, string? Brand, string? NameAz, string? NameEn, string? ImageKey, string? Volume, string? ColorAz, string? ColorEn, string? ColorCode, decimal? Price, decimal? SalePrice, int DiscountPercent, decimal LineTotal)`
  - `CartValidationModel(ImmutableList<CartLineResultModel> Lines, decimal Subtotal, decimal Total, decimal Savings)`
  - `IValidateCartQuery.QueryAsync(ImmutableList<CartLineModel> lines) → Task<CartValidationModel>`
  - `POST api/v1/cart/validate`, body `{ "lines": [{ "variantId", "quantity" }] }`
- Rules:
  - **Request validation** (DataAnnotations → 400 ValidationProblemDetails):
    - `lines` is 1–100 items.
    - `quantity` is 1–99.
  - **Merging:** duplicate variant ids are merged (quantities summed, capped at 99), keeping the first one's position.
  - **Status:**
    - `NotFound`: the variant is missing or its product is inactive. Product fields are null and `LineTotal` is 0.
    - `OutOfStock`: product fields are filled and `LineTotal` is 0.
  - **Totals:** only `Ok` lines count.
    - `Subtotal = Σ price × qty`
    - `Total = Σ effective × qty`
    - `Savings = Subtotal − Total`
  - The image is the product's first image.

- [ ] **Step 1: Write the failing tests** (spec §9 + Review Focus 4):
  - `Totals_match_spec_example`: Valentino 100 ml at price 250, sale 199, quantity 2 → `lineTotal` 398, `subtotal` 500, `total` 398, `savings` 102.
  - `Out_of_stock_and_unknown_lines_are_flagged_not_failed`: one OutOfStock, one random GUID → NotFound, 200, and totals exclude both.
  - `Duplicate_lines_are_merged_and_capped`: (v, 60) + (v, 60) → one line with quantity 99.
  - `Inactive_product_line_is_not_found`
  - `Invalid_requests_return_400`: an empty list, quantity 0, quantity 100, and 101 lines.
- [ ] **Step 2: Run.** Expected: FAIL.
- [ ] **Step 3: Implement.**
- [ ] **Step 4: Run.** Expected: PASS.
- [ ] **Step 5: Commit.** `git commit -m "Add cart validation endpoint"`

### Task 10: Public store settings and banners

**Files:**
- Create: `BestSecret.Settings/{Models/StoreSettingsModel.cs, Models/BannerModel.cs, Queries/IGetStoreSettingsQuery.cs, Queries/IGetActiveBannersQuery.cs}` + `.Implementation`
- Create: `Api/Features/Store/StoreController.cs`
- Test: `tests/BestSecret.Api.IntegrationTests/Store/StoreTests.cs`

**Interfaces:**
- Produces:
  - `StoreSettingsModel(string WhatsappNumber, string? PhoneDisplay, string? Email, string? AddressAz, string? AddressEn, string? InstagramUrl, string? FacebookUrl, string? TiktokUrl, string CurrencyCode)`
  - `BannerModel(Guid Id, string? TitleAz, string? TitleEn, string? SubtitleAz, string? SubtitleEn, string? ButtonTextAz, string? ButtonTextEn, string? LinkUrl, string ImageKey)`
  - `GET api/v1/settings`
  - `GET api/v1/banners`: active banners with a non-null `image_key`, ordered by `sort_order`.

- [ ] **Step 1: Write the failing tests.**
  - `Settings_return_seeded_whatsapp_number`: `whatsappNumber` is `"994703408434"` and `currencyCode` is `"AZN"`.
  - `Banners_return_only_active_with_image_in_order`: insert rows with SQL.
- [ ] **Step 2: Run.** Expected: FAIL.
- [ ] **Step 3: Implement.**
- [ ] **Step 4: Run.** Expected: PASS.
- [ ] **Step 5: Commit.** `git commit -m "Add public settings and banners endpoints"`

### Task 11: Sitemap and robots

**Files:**
- Create: `BestSecret.Products/Queries/IGetActiveProductSlugsQuery.cs` (+ `Models/ProductSlugsModel.cs`) + implementation
- Create: `Api/Features/Seo/SeoController.cs`, `Api/Features/Seo/SitemapBuilder.cs`
- Test: `tests/BestSecret.Api.IntegrationTests/Seo/SeoTests.cs`

**Interfaces:**
- Consumes: `IGetAudiencesQuery`, `IGetActiveCategoryTreeQuery`, `Site.BaseUrl`.
- Produces:
  - `ProductSlugsModel(string SlugAz, string SlugEn, DateTime UpdatedAt)`
  - `IGetActiveProductSlugsQuery.QueryAsync() → ImmutableList<ProductSlugsModel>`
  - `static string SitemapBuilder.Build(Uri baseUrl, IEnumerable<(string Az, string En, DateTime? LastMod)> pages)`
  - `GET /sitemap.xml` (`application/xml`)
  - `GET /robots.txt` (`text/plain`)
- **URL patterns** (spec §10.3; they must match the Angular routes in Plan 3):
  - Home: `/` and `/en`
  - Audience: `/{slug_az}` and `/en/{slug_en}`
  - Category (including children): `/kateqoriya/{slug_az}` and `/en/category/{slug_en}`
  - Product: `/mehsul/{slug_az}` and `/en/product/{slug_en}`
- **Sitemap format:**
  - Each page emits two `<url>` entries, one for AZ and one for EN.
  - Each entry carries `xhtml:link rel="alternate"` for `az`, `en` and `x-default` (→ AZ).
  - Products include `<lastmod>` (`yyyy-MM-dd`).
- **robots.txt**, exactly:

```
User-agent: *
Disallow: /admin
Disallow: /api/
Sitemap: {BaseUrl}/sitemap.xml
```

- [ ] **Step 1: Write the failing tests.**
  - `Sitemap_lists_home_audiences_categories_and_active_products_in_both_languages`:
    - Parse with `XDocument`.
    - Contains `https://bestsecret.test/mehsul/sauvage` with an alternate `en` → `https://bestsecret.test/en/product/sauvage`.
    - Excludes inactive products.
  - `Robots_points_to_sitemap`
- [ ] **Step 2: Run.** Expected: FAIL.
- [ ] **Step 3: Implement.**
- [ ] **Step 4: Run.** Expected: PASS.
- [ ] **Step 5: Commit.** `git commit -m "Add sitemap and robots endpoints"`

### Task 12: Development seed (POC catalog)

**Files:**
- Create: `Api/DevSeed/dev-catalog.json`, `Api/DevSeed/DevCatalogSeeder.cs` (hosted service, registered after migrations, only when `IHostEnvironment.IsDevelopment()`)
- Test: `tests/BestSecret.Api.IntegrationTests/DevSeedTests.cs`

**Interfaces:**
- Consumes: `ICreateCategoryCommand`, `ISaveProductCommand`, `IGetAudiencesQuery`.
- Produces:
  - `dev-catalog.json` in the **import format of spec §7.7**. Plan 5's importer reuses this file and loads its `imageUrls`. This seeder ignores images.
  - `DevCatalogSeeder.SeedAsync(CancellationToken)`. It is internal and callable from tests, and does nothing when `products` already has rows.
- **Data:** copy `poc/index.html` `SEED.categories` (8 top-level categories plus `makeup-lips` and `makeup-face`, keeping their order) and all 25 `SEED.products`. Mapping:
  - `externalRef` = `"poc:" + id`.
  - A POC product without `variants` becomes one variant from its top-level `price`, `salePrice`, `volume`, `color` and `code`.
  - `defaultVid` → `IsDefault`.
  - `imageUrls` are the full Unsplash URLs the POC's `IMG()` builds.
  - Flags and `active` carry over.

- [ ] **Step 1: Write the failing test.** `Seed_creates_poc_catalog_once`:
  - In the Testing environment, call `SeedAsync` directly, twice.
  - Expect 25 products, 10 categories, `GET api/v1/products?pageSize=60` → `totalCount` equal to the POC's active count, and `GET api/v1/products?q=03` → exactly the Best Secret Beauty Liquid Foundation.
- [ ] **Step 2: Run.** Expected: FAIL.
- [ ] **Step 3: Write `dev-catalog.json` and the seeder.**
- [ ] **Step 4: Run the full suite** with `dotnet test backend/BestSecret.slnx`. Expected: all PASS, 0 warnings.
- [ ] **Step 5: Manual check.**
  1. `docker compose -f deploy/docker-compose.dev.yml up -d`
  2. `dotnet run --project backend/src/BestSecret.Api`
  3. Open `http://localhost:5080/scalar/v1`.
  4. Expected: `GET /api/v1/products` returns the POC products.
- [ ] **Step 6: Commit.** `git commit -m "Add development seed with POC catalog"`
