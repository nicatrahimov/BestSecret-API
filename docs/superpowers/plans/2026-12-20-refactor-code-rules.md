# Refactor to the code rules — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development to implement this plan task-by-task.

**Goal:** Bring the Plan 1 backend in line with three rules the owner added to `CLAUDE.md`, with no change in behaviour:
- one type per file;
- no static methods or static classes;
- unit tests for every class with logic.

**Architecture:**
- Static helpers become `internal sealed` instance classes behind interfaces, registered in DI and injected.
- Pure logic now buried in queries and commands moves into injectable classes (mappers, calculators, builders), so that it can be unit tested.
- New unit-test projects sit beside the existing integration tests.

**Tech Stack:** .NET 10, xUnit v3 (Microsoft.Testing.Platform runner), NSubstitute for test doubles, Dapper, Npgsql.

**Spec:** `docs/superpowers/specs/2026-12-20-best-secret-platform-design.md`. Project rules: `CLAUDE.md`.

## Global Constraints

### The three new rules (`CLAUDE.md`, verbatim intent)

- **One type per file.** Each `.cs` file holds exactly one class, record, interface or enum, and the file is named after the type. No nested or private helper types share a file. This includes Dapper row records.
- **No `static`.** There are no static methods, static classes or static lambdas.
  - Exceptions: the `Program` entry point, the DI extension methods (`DependencyInjection`, `ServiceRegistrator`), `const` fields, and xUnit `MemberData`/`TheoryData` sources (xUnit requires them to be static).
  - `static readonly` fields are allowed only for immutable constant values.
- **Unit tests for every class with logic.** They live in `tests/BestSecret.<Project>.Tests`, with dependencies substituted through their interfaces. Integration tests stay as they are.

### Existing rules still apply (`CLAUDE.md`)

- `net10.0`, `TreatWarningsAsErrors`, and zero warnings.
- Package versions live in `backend/Directory.Packages.props`.
- Contracts projects hold only interfaces, `sealed record` models, enums and exceptions, and reference no packages.
- Implementations are `internal sealed` and registered in `DependencyInjection.AddBestSecret<Feature>()`.
- Raw SQL text and every SQL alias stay byte-identical. This refactor changes no SQL.
- Commits are a single title line, with no body and no attribution.

### Behaviour

- Every one of the 95 existing tests keeps passing.
- Integration tests are not edited, except where a test calls a removed static helper, which is a mechanical replacement.
- Public HTTP responses are unchanged.

### Hygiene

- The untracked `backend/src/BestSecret.Api/Properties/launchSettings.json` belongs to the owner's IDE. Never stage or delete it.

## Review Focus

1. A static helper is replaced by an instance class but is never registered in DI. The app then fails at startup or on first request. The integration tests must still start the host and hit every endpoint.
2. Logic changes while being moved. Rounding, slug suffixing, the İ→i fold, apostrophe stripping and cart merge order must all be identical.
3. Multi-type files are split, but types become `public` when they were `internal`, or the reverse. Visibility must stay the same, unless a test project needs `InternalsVisibleTo`.
4. A unit test only re-asserts a mock's setup, or a test runs real Postgres. Unit tests exercise real logic with fakes at the boundaries.

---

### Task 1: Remove static and split multi-type files

**Files:**
- Create: `backend/src/BestSecret.Common.Implementation/` with a `.csproj`, `DependencyInjection.cs`, and one file per implementation.
- Add the new project to `BestSecret.slnx` under `/Infrastructure/Common/`.
- Modify: every file under `backend/src` and `backend/tests` that `grep -rnE '\bstatic\b'` lists, apart from the allowed exceptions. Also modify every file that declares more than one top-level type.

**Interfaces (Produces):**
- **BestSecret.Common** (contracts only, no packages):
  - `ISearchTextBuilder`:
    - `string Normalize(string? text)`
    - `string Build(IEnumerable<string?> parts)`, or whatever parameter shapes the current `SearchText.Build` has
    - `ImmutableList<string> Tokens(string? query)`, matching the current return type
  - `ISlugGenerator`: the current `Slug.From` and `Slug.MakeUnique` signatures, as instance methods.
  - `IPriceCalculator`: the current `Price.Effective` and `Price.DiscountPercent` signatures, as instance methods.
- **BestSecret.Common.Implementation:**
  - `internal sealed` classes `SearchTextBuilder`, `SlugGenerator` (uses `ISearchTextBuilder`) and `PriceCalculator`.
  - `DependencyInjection.AddBestSecretCommon()`, registered as singletons because they are stateless. Call it from `ServiceRegistrator`.
- **BestSecret.Api:**
  - `ISitemapBuilder` plus `internal sealed SitemapBuilder`. It replaces the static `SitemapBuilder.Build` and keeps the same signature and output.
  - `SeoController` injects it.
- **Logic extracted so that it can be unit tested in Task 2.** Each piece is an interface plus an `internal sealed` class in the same `.Implementation` project, registered in its `DependencyInjection`. Move each body unchanged.
  - `ISaveProductValidator`: `SaveProductValidator` becomes an instance class injected into `SaveProductCommand`.
  - Product row-to-model mapping in `GetCatalogPageQuery`, `GetProductBySlugQuery` and `ValidateCartQuery`. Extract one mapper per query, for example `ICatalogItemMapper`.
  - Cart line merging and totals from `ValidateCartQuery`, for example `ICartCalculator`.
  - Category tree assembly from `GetActiveCategoryTreeQuery`, for example `ICategoryTreeBuilder`.
  - Category name and slug validation in `CreateCategoryCommand`, if it is a static helper today.
  - Remaining private static helpers with no real logic (formatting, small guards) become private instance methods.
- **Rows:** every Dapper row record moves to its own file, for example `Queries/Rows/CatalogItemRow.cs`, and keeps its accessibility.
- **Lambdas:** drop the `static` modifier from every static lambda.
- **`DevCatalogSeeder`:** keep it as a hosted service and remove its static members.
- **`ValidateCartRequest`:** split it so the request and the line request are separate files.
- **Tests:** static helper methods in `backend/tests` become instance methods. xUnit data sources stay static.
- **`CLAUDE.md`:** extend the "No static" rule's exception list to: `const`, immutable `static readonly` values, and xUnit `MemberData`/`TheoryData` sources.

**Steps:**
- [ ] **Step 1: Create the Common.Implementation project, its DI, and the instance services.**
  - Make `BestSecret.Common` contracts-only.
  - Move `Price`, `SearchText` and `Slug` logic into `PriceCalculator`, `SearchTextBuilder` and `SlugGenerator`. Keep every character-mapping table and rounding mode identical.
- [ ] **Step 2: Rewrite `BestSecret.Common.Tests` to test the new classes.**
  - Construct them directly. Add `InternalsVisibleTo("BestSecret.Common.Tests")` to Common.Implementation.
  - The same rows must pass unchanged.
- [ ] **Step 3: Update every consumer to inject the interfaces.** This covers `SaveProductCommand`, `CreateCategoryCommand`, the queries, `DevCatalogSeeder`, and anything else that called `SearchText`, `Slug` or `Price`.
- [ ] **Step 4: Extract the injectable logic classes listed above, and `ISitemapBuilder`.** Register them all.
- [ ] **Step 5: Finish the cleanup.**
  - Split every multi-type file.
  - Convert the remaining private static helpers.
  - Remove static lambdas.
  - Fix the static helpers in tests.
- [ ] **Step 6: Update the `CLAUDE.md` exception list and the Layout block.** Layout adds `BestSecret.Common.Implementation` under `src`.
- [ ] **Step 7: Verify.**
  - Run `dotnet build backend/BestSecret.slnx -warnaserror`. Expected: 0 warnings.
  - Run `dotnet test backend/BestSecret.slnx`. Expected: 95 passed.
  - Check for remaining `static`:
    ```
    grep -rnE '\bstatic\b' --include=*.cs backend/src backend/tests | grep -v /obj/
    ```
    Expected: only `Program`, `DependencyInjection.cs`, `ServiceRegistrator.cs`, `const`, immutable `static readonly`, and xUnit data sources.
  - Check that every `.cs` file under `backend/src` and `backend/tests` declares exactly one top-level type.
- [ ] **Step 8: Commit** (one or more commits, single-line titles), for example `Replace static helpers with injected services`.

### Task 2: Unit test projects

**Files:**
- Modify: `backend/Directory.Packages.props` to add `NSubstitute` at its latest stable version.
- Create:
  - `backend/tests/BestSecret.Products.Tests`
  - `backend/tests/BestSecret.Categories.Tests`
  - `backend/tests/BestSecret.Api.Tests`
  - Copy the `.csproj` shape of `BestSecret.Common.Tests`: xUnit v3, MTP, `TestContext.Current.CancellationToken` where needed.
- Add the new projects to `BestSecret.slnx` under `/Tests/`.
- Add `InternalsVisibleTo` for each test project to the project it tests.
- Modify: `CLAUDE.md` Layout to list the new test projects.

**Interfaces (Consumes):** the classes Task 1 extracted.

**Unit tests to write (each a real behaviour, with values taken from the spec and the integration tests):**
- **`SaveProductValidator`:**
  - Every rule: names, prices, sale price < price, at least one variant, exactly one default, and variant fields.
  - The rules that apply only to active products: both names, at least one category, at least one audience.
  - Inactive drafts are allowed.
  - All errors are collected in a single exception.
- **Catalog, detail and cart mappers:**
  - Effective price and discount percent.
  - Default variant selection.
  - Image ordering, if mapped in C#.
  - Null fields for NotFound cart lines.
- **Cart calculator:**
  - Merging duplicates in first-appearance order.
  - The cap at 99.
  - Totals count only Ok lines.
  - Savings = subtotal − total.
  - Example: 2 × 199 (was 250) gives total 398 and savings 102.
- **Category tree builder:**
  - Children under their parents, in sibling order.
  - Children of an inactive parent are hidden, if the builder decides that.
- **Category validation in `CreateCategoryCommand`:** if extracted, test it, using an `IBestSecretCommand` substitute only where needed.
- **`SitemapBuilder`:**
  - The AZ and EN URL patterns: `/`, `/en`, `/{audience}`, `/kateqoriya/{slug}`, `/en/category/{slug}`, `/mehsul/{slug}`, `/en/product/{slug}`.
  - The `az`, `en` and `x-default` alternates, with `x-default` pointing to the AZ URL.
  - `lastmod` in `yyyy-MM-dd`, on products only.
  - No double slash, whether `BaseUrl` has a trailing slash or not.
- **`SeoController`:**
  - The exact robots.txt text, with the query interfaces substituted.
- **`GetProductsRequest`:**
  - Clamping of page and pageSize.
  - Sort parsing.
- **`ValidateCartRequest.Validate`:**
  - A null line gives an error keyed `Lines`.

**Steps:**
- [ ] **Step 1: Add the NSubstitute version and the three test projects.** Then build: 0 warnings.
- [ ] **Step 2: Write the tests above.**
  - Run each new class: `dotnet test backend/BestSecret.slnx --filter-class "*ClassName"`. Expected: PASS.
  - Prove one test per class can fail: break the assertion temporarily, see it RED, then restore it. Record the evidence in the report.
- [ ] **Step 3: Update the `CLAUDE.md` Layout and the Commands note.** The unit tests need no Docker.
- [ ] **Step 4: Verify.**
  - Run `dotnet build backend/BestSecret.slnx -warnaserror`. Expected: 0 warnings.
  - Run `dotnet test backend/BestSecret.slnx`. Expected: all pass, 95 + the new tests.
- [ ] **Step 5: Commit** (single-line titles), for example `Add unit tests for products, categories and API`.
