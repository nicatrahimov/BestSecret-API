# Best Secret

Perfume and cosmetics shop for Azerbaijan: .NET 10 API (this repo, `backend/`), Angular storefront and admin panel (later plans).

## Commits

- Every commit message is a single title line: `git commit -m "<title>"`.
- Never add a description or body.
- Never add a `Co-Authored-By` trailer or any other attribution.

## Layout

```
.github/workflows/backend.yml   CI: build + test
deploy/docker-compose.dev.yml   local Postgres 18
global.json                    pins the .NET SDK
backend/
  BestSecret.slnx  Directory.Build.props  Directory.Packages.props  .editorconfig
  src/    BestSecret.Api, BestSecret.<Feature>(+ .Implementation), Admins (+ .Implementation), Storage (+ .Implementation), Configuration, Logging, Sql, Common (+ .Implementation)
  tests/  BestSecret.Api.IntegrationTests (WebApplicationFactory + Testcontainers Postgres)
          BestSecret.Admins.Tests, BestSecret.Storage.Tests, BestSecret.Settings.Tests, BestSecret.Audiences.Tests,
          BestSecret.Common.Tests, BestSecret.Products.Tests, BestSecret.Categories.Tests, BestSecret.Api.Tests (unit tests, NSubstitute, no Docker)
docs/superpowers/   spec, roadmap, plans
```

The backend mirrors `derived-data-report-api` (contracts project + `.Implementation` project per feature, `Startup` + `ServiceRegistrator`); see spec section 7.1.

## Commands

```
docker compose -f deploy/docker-compose.dev.yml up -d    # dev database (host port 5433: a local Windows Postgres may occupy 5432)
dotnet build backend/BestSecret.slnx
dotnet test backend/BestSecret.slnx                      # all tests; the integration tests need Docker (Testcontainers)
dotnet test --project backend/tests/BestSecret.Products.Tests   # one unit-test project, no Docker (Common, Categories, Products, Api)
dotnet test backend/BestSecret.slnx --filter-class "*ClassName"   # one class; `--filter` does not work (MTP runner)
```

Set `JWT__SIGNINGKEY` (at least 32 UTF-8 bytes), `ADMIN__USERNAME` and `ADMIN__PASSWORD` for first-admin seeding, and `STORAGE__IMAGESPATH` for image storage. The Development login is `admin` / `admin-dev-password`.

## Rules

- `net10.0`, nullable, `TreatWarningsAsErrors`: the build has zero warnings.
- Package versions live in `backend/Directory.Packages.props`.
- Contracts projects hold only interfaces, `sealed record` models, enums and exceptions, and reference no packages. Implementations are `internal sealed`, registered in `DependencyInjection.AddBestSecret<Feature>()`.
- Query interfaces expose `QueryAsync`, command interfaces `ExecuteAsync`. Collections are `ImmutableList<T>`.
- Dapper with raw SQL (`"""` literals), `snake_case` identifiers, every column aliased to the record parameter name in PascalCase.
- Ids are `uuid` from `Guid.CreateVersion7()`.
- Routes are explicit per action (`api/v1/...`), JSON camelCase, errors are `ProblemDetails`.
- No connection string with a password in `appsettings.json`; the dev password is allowed only in `appsettings.Development.json` and `deploy/docker-compose.dev.yml`.
- Not copied from the reference: Windows-service hosting, IdentityServer/static-token auth, file logging.
- One type per file: one class, record, interface or enum per `.cs` file, named after the type. No nested or private helper types in the same file.
- No static methods or static classes. Logic lives in instance classes behind an interface, registered in DI and injected. Exceptions: the `Program` entry point, the DI extension classes (`DependencyInjection`, `ServiceRegistrator`), `const`, immutable `static readonly` values, and xUnit `MemberData`/`TheoryData` sources.
- Write unit tests for every class with logic (validators, builders, helpers, queries' mapping), in `tests/BestSecret.<Project>.Tests`, with database and I/O dependencies replaced through their interfaces; pure collaborators (e.g. `PriceCalculator`, `SearchTextBuilder`) may be used as-is. Integration tests in `BestSecret.Api.IntegrationTests` stay on top, for HTTP and SQL.

## Docs

- Spec: [docs/superpowers/specs/2026-12-20-best-secret-platform-design.md](docs/superpowers/specs/2026-12-20-best-secret-platform-design.md)
- Roadmap: [docs/superpowers/plans/2026-12-20-best-secret-roadmap.md](docs/superpowers/plans/2026-12-20-best-secret-roadmap.md)
