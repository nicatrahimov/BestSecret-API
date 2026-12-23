# Plan 2 — Admin API Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Every `api/v1/admin/*` endpoint from spec §7.4, behind a JWT cookie login. That covers first-admin seed, admin users, product, category, audience, banner and settings management, image upload with WebP resizing, and the dashboard.

**Architecture:**
- Same layout as Plan 1: each feature is a contracts project plus an `.Implementation` project, and Dapper runs raw SQL.
- Two new features: `Admins` (users, passwords, sessions) and `Storage` (image files, SkiaSharp).
- Authentication is a JwtBearer scheme that reads its token from the `bs_admin` cookie.
- Feature exceptions derive from three shared base exceptions. One `IExceptionHandler` maps them to 400, 404 and 409 `ProblemDetails`.
- Controllers stay thin. Orchestration such as "save the files, then insert rows, and delete the files if that fails" lives in feature commands, which are unit-tested.

**Tech Stack:** .NET 10, ASP.NET Core controllers, Microsoft.AspNetCore.Authentication.JwtBearer, the built-in rate limiter, Microsoft.Extensions.Identity.Core (`PasswordHasher<T>` only), SkiaSharp, Dapper, Npgsql, xUnit v3, NSubstitute and Testcontainers.

**Spec:** `docs/superpowers/specs/2026-12-20-best-secret-platform-design.md`. Sections §7.2–§7.6, §8, §10.5 (which admin screens need which data) and §11 apply. The Plan 2 deferred items in `docs/superpowers/plans/2026-12-20-plan-1-followups.md` are folded into the tasks below. Code: `C:\PersonalProjects\BestSecret-API`. Rules: `AGENTS.md`.

## Global Constraints

- **Rules from `AGENTS.md`, all binding:**
  - Commits are a single title line, with no body and no attribution.
  - `net10.0` and zero warnings.
  - Package versions are central.
  - Contracts projects hold only interfaces, `sealed record` models, enums and exceptions, and reference no packages.
  - Implementations are `internal sealed` and registered in `DependencyInjection.AddBestSecret<Feature>()`.
  - Queries expose `QueryAsync` and commands expose `ExecuteAsync`. Collections are `ImmutableList<T>`.
  - SQL is raw `"""` text with `snake_case` identifiers, and every column is aliased to the PascalCase record parameter name in constructor order.
  - Ids are `Guid.CreateVersion7()`.
  - Routes are explicit per action, JSON is camelCase, and errors are `ProblemDetails`.
  - One type per file.
  - No `static`. The exceptions are DI extension classes, `const`, immutable `static readonly` values and xUnit data sources.
  - Unit tests for every class with logic, in `tests/BestSecret.<Project>.Tests`. Database and I/O dependencies are substituted; pure collaborators are used as they are.
- **Packages:** add to `Directory.Packages.props` at these versions.
  - `Microsoft.AspNetCore.Authentication.JwtBearer` 10.0.8 and `Microsoft.Extensions.Identity.Core` 10.0.8, matching the other ASP.NET 10.0.8 packages.
  - `SkiaSharp` and `SkiaSharp.NativeAssets.Linux.NoDependencies`, latest stable 3.x, the same version for both. The Linux assets are needed for CI and Docker.
- **Authentication (spec §7.5):**
  - **Cookie:** `bs_admin`, `HttpOnly`, `Secure`, `SameSite=Strict`, `Path=/api`, 8-hour lifetime.
  - **Token:** an HMAC-SHA256 JWT with key `Jwt:SigningKey` (env `JWT__SIGNINGKEY`), at least 32 bytes. An empty or short key stops startup with a clear message. Issuer and audience are both `bestsecret`.
  - **Who must authenticate:** every `api/v1/admin/*` route except `POST api/v1/admin/auth/login`. Everything else stays anonymous.
- **Passwords:**
  - `PasswordHasher<T>` from `Microsoft.Extensions.Identity.Core`; no Identity tables and no EF.
  - A password is 10–128 characters.
  - A username is 3–50 characters from `[A-Za-z0-9._-]`, unique case-insensitively. The `lower(username)` unique index already exists.
- **Errors:**
  - **400:** `ValidationProblemDetails` whose `errors` keys are camelCase request paths, e.g. `nameAz` or `variants[0].price`.
  - **404:** for an unknown id.
  - **409:** `ProblemDetails` for conflicts. Postgres unique violation `23505` also gives 409 with detail `"A record with the same value already exists."`
  - **429:** for login rate limiting.
- **Images (spec §7.6):**
  - **Limits:** max 10 MB per file and 1–10 files per upload. A file is accepted only if SkiaSharp decodes it as JPEG, PNG or WebP; the extension and content type are ignored. Max 40 megapixels.
  - **Orientation:** EXIF orientation is applied, so photos are stored upright.
  - **Output files:** `{key}-{w}.webp` for w ∈ {400, 800, 1600}. Each file's width is `min(w, originalWidth)`, so all three files always exist and none is upscaled. WebP quality is 80.
  - **Keys:** the DB stores the key without size or extension: `products/{productId}/{imageId}`, `categories/{categoryId}/{imageId}`, `audiences/{audienceId}/{imageId}`, `banners/{bannerId}/{imageId}`. A replaced image gets a new id.
  - **Root folder:** `Storage:ImagesPath`, default `/data/images`. A relative path is resolved against the content root.
- **Secrets:** development credentials come from the ignored root .env. The local images path stays in `appsettings.Development.json`. `appsettings.json` keeps empty values.
- **Business rules (spec §8 plus the Plan 1 refinement):** rule 3 (both names, ≥ 1 category, ≥ 1 audience) applies to **active** products. An inactive product may be a draft.
- **Public endpoints do not change behaviour.** All existing integration tests stay green.

## Review Focus

1. **An admin route without authorization.** A forgotten `[Authorize]` exposes writes to anyone.
   - Every endpoint whose route starts with `api/v1/admin/`, except login, must require authorization.
   - Without the cookie it returns 401 `ProblemDetails`.
   - Test in Task 3: enumerate the endpoint data source, not a hand-kept list.
2. **Activating an incomplete draft through the list toggle.** `PATCH …/flags` with `isActive: true` must apply rule 3 and return 400 for a draft with one name, no category or no audience. It must not bypass the editor's validation. Test in Task 7.
3. **Hostile or awkward uploads.** Each case below must give 400 with key `files`, with no file left on disk and no row:
   - a text file renamed `.jpg`;
   - an empty file;
   - an 11 MB file;
   - a 0-file request;
   - 11 files.

   A JPEG with EXIF orientation 6 (rotated phone photo) is stored upright, so its stored width and height are swapped. Test in Task 5 (processor) and Task 8 (endpoint).
4. **Category changes that break the catalog.** Each case must be refused or kept consistent:
   - Renaming a category: products are then found by the new name and no longer by the old one, because `search_text` is rebuilt.
   - Moving a category under itself, under its own child, or under a subcategory (a third level): 400.
   - Deleting a top-level category that is the only category of an active product: 409 with `productCount`.
   - Deleting a subcategory: its product links move to the parent.

   Tests in Tasks 9 and 10.
5. **Losing admin access, or keeping it too long.** Each case below must hold:
   - Deleting yourself or the last admin returns 409.
   - A wrong current password on change returns 400.
   - A deleted admin's cookie returns 401 on the next request.
   - After an admin's password is set or changed, older cookies return 401. The admin who changed their own password gets a fresh cookie and stays signed in.
   - A 6th login attempt within a minute from one IP returns 429.

   Tests in Tasks 3 and 4.

---

## File structure (new and changed)

```
backend/src/
  BestSecret.Common/Exceptions/            ValidationFailedException, NotFoundException, ConflictException (abstract)
  BestSecret.Configuration/Global/         + JwtConfiguration, AdminConfiguration, StorageConfiguration
  BestSecret.Sql.Implementation/Migrations/0003_admin_password_changed_at.sql
  BestSecret.Admins/ + .Implementation/    NEW: users, password hashing, sessions, first-admin seed
  BestSecret.Storage/ + .Implementation/   NEW: IImageStore, SkiaSharp processing
  BestSecret.Products(.Implementation)/    + admin list/detail/dashboard queries, flags/delete/image commands,
                                             search-text composer + rebuild command
  BestSecret.Categories(.Implementation)/  + admin tree/detail queries, update/delete/reorder/image commands
  BestSecret.Audiences(.Implementation)/   + by-id query, update/image commands
  BestSecret.Settings(.Implementation)/    + settings update, banner CRUD/image
  BestSecret.Api/
    Infrastructure/Errors/                 BestSecretExceptionHandler
    Infrastructure/Auth/                   cookie/JWT setup, token issuer, current-admin accessor
    HostedServices/FirstAdminHostedService.cs
    Features/Admin/{Auth,Users,Dashboard,Products,Categories,Audiences,Settings,Banners}/  controllers + Requests/
backend/tests/
  BestSecret.Admins.Tests  BestSecret.Storage.Tests  BestSecret.Audiences.Tests  BestSecret.Settings.Tests  (new)
  BestSecret.Api.IntegrationTests/Admin/...  (new test classes per area)
```

Solution folders: `/Features/Admins/` and `/Infrastructure/Storage/`, with the new test projects under `/Tests/`.

---

### Task 1: Shared exceptions and error mapping

**Files:**
- Create: `BestSecret.Common/Exceptions/{ValidationFailedException,NotFoundException,ConflictException}.cs`
- Create: `BestSecret.Api/Infrastructure/Errors/BestSecretExceptionHandler.cs`
- Modify: `ProductValidationException`, `CategoryValidationException` and `ProductNotFoundException` to derive from the new bases. Their constructors and properties stay the same.
- Modify: `ServiceRegistrator` to add `AddExceptionHandler<BestSecretExceptionHandler>()`. Also add `SystemTextJsonValidationMetadataProvider` to MVC's `ModelMetadataDetailsProviders`, so DataAnnotations errors use the JSON (camelCase) names, the same as the command errors. Update the Plan 1 tests that assert the PascalCase key `Lines` to `lines`.
- Modify: `BestSecret.Products.csproj` and `BestSecret.Categories.csproj` to reference `BestSecret.Common` (contract to contract).
- Test: `tests/BestSecret.Api.Tests/Errors/BestSecretExceptionHandlerTests.cs`, plus Plan 1's deferred slug tests in `BestSecret.Common.Tests`.

**Interfaces (Produces):**
- `public abstract class ValidationFailedException(IReadOnlyDictionary<string, string[]> errors) : Exception`. It exposes `Errors`.
- `public abstract class NotFoundException(string message) : Exception`.
- `public abstract class ConflictException(string message, IReadOnlyDictionary<string, object?> extensions) : Exception`. It exposes `Extensions`; for example `{ "productCount": 3 }` becomes ProblemDetails extension members.
- `BestSecretExceptionHandler : IExceptionHandler`. Its mapping:

  | Exception | Status | Body |
  |---|---|---|
  | `ValidationFailedException` | 400 | `ValidationProblemDetails` |
  | `NotFoundException` | 404 | `ProblemDetails` |
  | `ConflictException` | 409 | `ProblemDetails`, with `Extensions` copied in |
  | `PostgresException` with `SqlState == "23505"` | 409 | `ProblemDetails` with the detail from Global Constraints |
  | anything else | not handled (`false`) | the default 500 |

  It writes through `IProblemDetailsService`.

- [ ] **Step 1: Write the failing handler unit tests** (with a `DefaultHttpContext` and a substituted `IProblemDetailsService` that captures the context):
  - `Validation_exception_becomes_400_with_errors`: `errors["nameAz"]` is passed through.
  - `Not_found_becomes_404`.
  - `Conflict_becomes_409_with_extensions`: `productCount` = 3.
  - `Unique_violation_becomes_409`.
  - `Other_exceptions_are_not_handled`: it returns false.
- [ ] **Step 2: Add the deferred Common tests** to `SlugGeneratorTests`:
  - `ı`/`ğ` transliteration: `"Qığılcım"` → `"qigilcim"`.
  - `From(null)` gives the fallback.
  - Truncation at 80 characters never leaves a trailing `-`.
- [ ] **Step 3: Run and see RED.** Run `dotnet test backend/BestSecret.slnx --filter-class "*BestSecretExceptionHandlerTests"`. Expected: FAIL, because the type does not exist.
- [ ] **Step 4: Implement the three base exceptions and the handler, then re-base the existing exceptions.**
- [ ] **Step 5: Run the handler tests and the full suite.** Expected: PASS, with every Plan 1 test still green.
- [ ] **Step 6: Commit** with title `Add shared exceptions and ProblemDetails mapping`.

### Task 2: Configuration, Admins feature, first-admin seed

**Files:**
- Create: `BestSecret.Configuration/Global/{JwtConfiguration,AdminConfiguration,StorageConfiguration}.cs`.
- Modify: `GlobalConfiguration` to add them.
- Modify: `appsettings.json`, with the empty values listed below.
- Modify: `appsettings.Development.json`, with dev values. The dev admin is `admin` / `<password from .env>`, the JWT key is set in .env, and the images path is `data/images`.
- Modify: `.gitignore` to add `backend/src/BestSecret.Api/data/`.
- Create: migration `0003_admin_password_changed_at.sql`: `ALTER TABLE admin_users ADD COLUMN password_changed_at timestamptz NOT NULL DEFAULT now();`.
- Create: `BestSecret.Admins` and `BestSecret.Admins.Implementation`, plus `BestSecret.Api/HostedServices/FirstAdminHostedService.cs`.
- Modify: `BestSecretApiFactory` to set `Admin:Username=admin`, `Admin:Password=admin-test-password`, a test `Jwt:SigningKey` (64 characters), `Admin:LoginAttemptsPerMinute=1000`, and `Storage:ImagesPath` = a per-factory temp directory that is deleted on dispose.
- Test: `tests/BestSecret.Admins.Tests` (new project), plus `tests/BestSecret.Api.IntegrationTests/Admin/FirstAdminTests.cs`.

**Configuration records:**

| Record | Fields | `appsettings.json` value |
|---|---|---|
| `JwtConfiguration` | `string SigningKey` | `""` |
| `AdminConfiguration` | `string? Username, string? Password, int LoginAttemptsPerMinute` | `""`, `""`, `5`. Every key is present because the binder needs all constructor parameters; a blank value counts as missing. |
| `StorageConfiguration` | `string ImagesPath` | `"/data/images"` |

**Interfaces (Produces):**

Contracts in `BestSecret.Admins`:
- **Models:**
  - `AdminUserModel(Guid Id, string Username, DateTime CreatedAt, DateTime? LastLoginAt)`
  - `AdminSessionModel(Guid Id, string Username, DateTime PasswordChangedAt)`
- **Enum:** `FirstAdminResult { Created, AlreadyExists, MissingCredentials }`
- **Exceptions:**
  - `AdminValidationException : ValidationFailedException`
  - `AdminNotFoundException(Guid) : NotFoundException`
  - `AdminConflictException(string) : ConflictException`
- **Commands and queries:**

  | Interface | Signature |
  |---|---|
  | `IEnsureFirstAdminCommand` | `Task<FirstAdminResult> ExecuteAsync(string? username, string? password)` |
  | `IAuthenticateAdminCommand` | `Task<AdminUserModel?> ExecuteAsync(string username, string password)` |
  | `IGetAdminSessionQuery` | `Task<AdminSessionModel?> QueryAsync(Guid adminId)` |

`IAuthenticateAdminCommand` returns null for an unknown user or a wrong password. When the username is unknown it still verifies against a fixed dummy hash, so the timing does not reveal which usernames exist. On success it sets `last_login_at = now()`.

Implementation in `BestSecret.Admins.Implementation`:
- `IAdminPasswordHasher` with `string Hash(string password)` and `bool Verify(string hash, string password)`. It wraps `PasswordHasher<AdminPasswordSubject>` from Microsoft.Extensions.Identity.Core, where `AdminPasswordSubject` is an internal marker class. `Verify` also accepts `SuccessRehashNeeded`.
- `IAdminUserValidator` with `IReadOnlyDictionary<string, string[]> ValidateUsername(string? username)` and `ValidatePassword(string? password, string key)`. The rules are those in Global Constraints. Its messages:
  - `"Username must be 3–50 characters: letters, digits, '.', '_' or '-'."`
  - `"Password must be 10–128 characters."`

`FirstAdminHostedService`:
- It is registered right after `DatabaseMigrationHostedService`, in every environment.
- `Created` → it logs Information.
- `MissingCredentials` → it logs Warning: `"No admin users exist and Admin:Username/Admin:Password are not set."`
- `AlreadyExists` → it does nothing.
- Invalid seed credentials (e.g. a 5-character password) throw an `AdminValidationException`, which stops startup.

**Startup validation:** `Jwt:SigningKey` shorter than 32 bytes in UTF-8 throws `"Jwt:SigningKey must be at least 32 bytes."` when configuration is first resolved, the same way Plan 1 handles an empty connection string.

- [ ] **Step 1: Write the failing unit tests.**
  - `AdminPasswordHasherTests`:
    - hash then verify is true;
    - a wrong password is false;
    - two hashes of the same password differ.
  - `AdminUserValidatorTests`, with theory rows:
    - `ab` ✗, `abc` ✓, a 51-character name ✗, `bad name` ✗, `a.b_c-d` ✓;
    - a 9-character password ✗, 10 ✓, 128 ✓, 129 ✗.
  - `EnsureFirstAdminCommandTests`, with a substituted transaction:
    - an existing row gives `AlreadyExists` and no insert;
    - a null or blank username or password gives `MissingCredentials`;
    - otherwise it inserts with the trimmed username and a hashed password (never the plain text) and returns `Created`;
    - an invalid password throws `AdminValidationException`.
  - `AuthenticateAdminCommandTests`:
    - an unknown user returns null and the hasher is still called once;
    - a wrong password returns null and does not update `last_login_at`;
    - success returns the model and updates `last_login_at`;
    - the username match is case-insensitive (`ADMIN` finds `admin`).
- [ ] **Step 2: Write the failing integration test `FirstAdminTests`.**
  - `First_admin_is_created_from_configuration`: after `CreateClient()`, `admin_users` has 1 row with username `admin` and a hash that is not equal to the password.
  - `Restart_does_not_create_a_second_admin`: create a second client on the same factory; the row count is still 1.
- [ ] **Step 3: Run and see RED.** Run `dotnet test backend/BestSecret.slnx --filter-class "*FirstAdminTests"`. Expected: FAIL.
- [ ] **Step 4: Implement** the configuration records, the migration, the Admins projects (with DI and `AddBestSecretAdmins()` in Startup), the hosted service and the test-factory settings. Add the projects to `BestSecret.slnx`.
- [ ] **Step 5: Run the new tests and the full suite.** Expected: PASS.
- [ ] **Step 6: Commit** with title `Add admins feature and first-admin seed`.

### Task 3: Login, logout, me, JWT cookie, authorization guard

**Files:**
- Create in `BestSecret.Api/Infrastructure/Auth/`:
  - `AuthServiceCollectionExtensions` (a DI extension class)
  - `IAdminTokenIssuer`, `AdminTokenIssuer`
  - `IAdminCookieWriter`, `AdminCookieWriter`
  - `ICurrentAdmin`, `CurrentAdmin`
  - `AdminSessionValidator`, the logic behind `OnTokenValidated`
- Create in `BestSecret.Api/Features/Admin/Auth/`:
  - `AdminAuthController`
  - `Requests/LoginRequest`
- Modify: `Startup` to call `UseRateLimiter()`, `UseAuthentication()` and `UseAuthorization()` after `UseRouting()`.
- Modify: `BestSecretApiFactory`, adding `Task<HttpClient> CreateAdminClientAsync()`. It creates a client with `BaseAddress = https://localhost` (so the `Secure` cookie is kept), posts the login with the factory's admin, asserts 200 and returns the client.
- Test:
  - `tests/BestSecret.Api.Tests/Auth/*Tests.cs`
  - `tests/BestSecret.Api.IntegrationTests/Admin/AuthTests.cs`
  - `tests/BestSecret.Api.IntegrationTests/Admin/AdminRoutesRequireAuthTests.cs`
  - `tests/BestSecret.Api.IntegrationTests/Admin/LoginRateLimitTests.cs`

**Interfaces (Produces):**

| Type | Members |
|---|---|
| `IAdminTokenIssuer` | `string Issue(AdminUserModel admin)`. The token carries `sub` = id, `name` = username, `iat`, and `exp` = now + 8 h. It uses `TimeProvider`, registered as `TimeProvider.System`, and `JsonWebTokenHandler`. |
| `IAdminCookieWriter` | `void Write(HttpResponse response, string token)` and `void Clear(HttpResponse response)`. It sets the cookie attributes from Global Constraints, with `Expires` = now + 8 h. |
| `ICurrentAdmin` | `Guid Id { get; }` and `string Username { get; }`, read from the authenticated principal. It throws if no admin is authenticated. |
| `AdminSessionValidator` | `Task<bool> IsValidAsync(Guid adminId, DateTimeOffset issuedAt)`. True when the admin exists and `issuedAt >= PasswordChangedAt` truncated to whole seconds. JwtBearer's `OnTokenValidated` calls `context.Fail(...)` when it is false. |

**JwtBearer setup:**
- Default scheme JwtBearer.
- `OnMessageReceived` reads `Request.Cookies["bs_admin"]`.
- `TokenValidationParameters`: issuer and audience `bestsecret`, the signing key from `IBestSecretConfiguration`, and `ClockSkew` 1 minute.
- Configure it through `AddOptions<JwtBearerOptions>(...).Configure<IBestSecretConfiguration>(...)`.

**Rate limiter:** policy `"login"` is a fixed window of 1 minute, partitioned by `RemoteIpAddress`, or `"unknown"` when there is none. `PermitLimit` = `Admin:LoginAttemptsPerMinute`, queue 0, and rejection status 429.

**Endpoints:**
- `POST api/v1/admin/auth/login` (`[AllowAnonymous]`, `[EnableRateLimiting("login")]`):
  - **Body:** `LoginRequest(string Username, string Password)`. Both are `[Required]`, max 50 and 128 characters.
  - **Success:** 200 with `{ id, username }` and the cookie set.
  - **Failure:** 401 `ProblemDetails` with detail `"Invalid username or password."`, the same for an unknown user and a wrong password.
- `POST api/v1/admin/auth/logout`: 204, and the cookie is cleared (`Max-Age=0`, same path).
- `GET api/v1/admin/auth/me`: 200 with `{ id, username }`.
- Every admin controller has `[Authorize]` at class level. The auth controller has `[Authorize]` too, with `[AllowAnonymous]` only on login.

**Note for Plan 5:** behind Caddy, `RemoteIpAddress` is Caddy's own address until forwarded headers are configured. This is recorded in the follow-ups and is not solved here.

- [ ] **Step 1: Write the failing unit tests.**
  - `AdminTokenIssuerTests`, with a fake `TimeProvider`:
    - the token validates with the key;
    - `sub`, `name`, `iss` and `aud` are correct;
    - `exp - iat` = 8 h.
  - `AdminCookieWriterTests`:
    - the `Set-Cookie` header contains `bs_admin=`, `httponly`, `secure`, `samesite=strict` and `path=/api`;
    - `Clear` writes an expired cookie on the same path.
  - `AdminSessionValidatorTests`, with a substituted `IGetAdminSessionQuery`:
    - a missing admin gives false;
    - `issuedAt` one second before `PasswordChangedAt` gives false;
    - `issuedAt` in the same second, or later, gives true.
  - `CurrentAdminTests`: the principal's claims map to `Id` and `Username`, and there is no principal, so it throws.
- [ ] **Step 2: Write the failing integration tests.**
  - `AuthTests`:
    - `Login_with_valid_credentials_sets_cookie_and_me_returns_admin`
    - `Login_with_wrong_password_returns_401_problem`
    - `Login_with_unknown_user_returns_same_401`: the same detail text.
    - `Me_without_cookie_returns_401_problem_json`
    - `Logout_clears_cookie_then_me_returns_401`
    - `Login_with_missing_fields_returns_400`
  - `AdminRoutesRequireAuthTests.Every_admin_endpoint_except_login_requires_authorization`:
    - Resolve `EndpointDataSource` from `factory.Services`.
    - Every `RouteEndpoint` whose `RoutePattern.RawText` starts with `api/v1/admin/` and is not the login route must have `IAuthorizeData` metadata and no `IAllowAnonymous`.
    - Assert that at least 1 endpoint matched. Later tasks add more, and this test covers them automatically.
  - `LoginRateLimitTests.Sixth_attempt_in_a_minute_returns_429`:
    - Use `factory.WithWebHostBuilder` to set `Admin:LoginAttemptsPerMinute=5`.
    - Attempts 1–5 with a wrong password return 401; the 6th returns 429.
- [ ] **Step 3: Run and see RED.** Run `--filter-class "*AuthTests"`. Expected: FAIL.
- [ ] **Step 4: Implement** the auth infrastructure, the controller, the Startup middleware order and the factory helper.
- [ ] **Step 5: Run the new tests and the full suite.** Expected: PASS.
- [ ] **Step 6: Commit** with title `Add admin login with JWT cookie and rate limit`.

### Task 4: Admin users and passwords

**Files:**
- Admins contracts and implementation:
  - `IGetAdminUsersQuery`
  - `ICreateAdminUserCommand`
  - `IDeleteAdminUserCommand`
  - `ISetAdminPasswordCommand`
  - `IChangeOwnPasswordCommand`
  - models `CreateAdminUserModel`
- `BestSecret.Api/Features/Admin/Users/AdminUsersController.cs` and its `Requests/`.
- `AdminAuthController`: add the change-password action.
- Test: `BestSecret.Admins.Tests` (one class per command) and `tests/BestSecret.Api.IntegrationTests/Admin/AdminUsersTests.cs`.

**Interfaces (Produces):**

| Interface | Signature | Behaviour |
|---|---|---|
| `IGetAdminUsersQuery` | `Task<ImmutableList<AdminUserModel>> QueryAsync()` | Ordered by `lower(username)`. |
| `ICreateAdminUserCommand` | `Task<Guid> ExecuteAsync(CreateAdminUserModel model)`, with `CreateAdminUserModel(string Username, string Password)` | Validates both fields. A duplicate (case-insensitive) throws `AdminValidationException` with key `username` and message `"This username is already taken."` |
| `IDeleteAdminUserCommand` | `Task ExecuteAsync(Guid adminId, Guid currentAdminId)` | Unknown id → `AdminNotFoundException`. Self → `AdminConflictException("You cannot delete your own account.")`. The last admin → `AdminConflictException("The last admin cannot be deleted.")`. |
| `ISetAdminPasswordCommand` | `Task ExecuteAsync(Guid adminId, string newPassword)` | Validates (key `password`), hashes, and sets `password_changed_at = now()`. Unknown id → not found. |
| `IChangeOwnPasswordCommand` | `Task ExecuteAsync(Guid adminId, string currentPassword, string newPassword)` | A wrong current password throws `AdminValidationException` with key `currentPassword`, message `"Current password is incorrect."` The new password is validated with key `newPassword`. Sets `password_changed_at`. |

**Endpoints:**

| Method | Route | Result |
|---|---|---|
| GET | `api/v1/admin/users` | 200 with a list |
| POST | `api/v1/admin/users` | body `{ username, password }`, 201 with `{ id }` |
| DELETE | `api/v1/admin/users/{id}` | 204, 404 or 409 |
| PUT | `api/v1/admin/users/{id}/password` | body `{ password }`, 204 |
| PUT | `api/v1/admin/auth/password` | body `{ currentPassword, newPassword }`, 204, and a new cookie is issued so the caller stays signed in |

- [ ] **Step 1: Write the failing unit tests** for each command, with a substituted transaction:
  - creating a duplicate gives the `username` error;
  - every delete case;
  - set and change both write a hash, not the plain text, and update `password_changed_at`;
  - a wrong current password gives the `currentPassword` error and no update.
- [ ] **Step 2: Write the failing integration tests in `AdminUsersTests`.**
  - `Create_list_and_delete_admin`
  - `Duplicate_username_differing_in_case_returns_400`
  - `Cannot_delete_self_returns_409`
  - `Admin_can_delete_another_admin`: admin A creates B, then A deletes B and gets 204.
  - The last-admin rule is tested only at unit level. Over HTTP the last admin is always the caller, so the self rule answers first. The command keeps the rule as a guard against two concurrent deletes.
  - `Deleted_admins_cookie_returns_401`
  - `Setting_password_invalidates_old_cookie`: admin B's session sets B's password, and B's old client gets 401 on `me`.
  - `Changing_own_password_keeps_caller_signed_in_and_old_password_fails_login`
  - `Wrong_current_password_returns_400_with_currentPassword_key`
- [ ] **Step 3: Run and see RED.** Expected: FAIL.
- [ ] **Step 4: Implement.**
- [ ] **Step 5: Run the new tests and the full suite.** Expected: PASS, and `AdminRoutesRequireAuthTests` now covers the new routes.
- [ ] **Step 6: Commit** with title `Add admin user management and password changes`.

### Task 5: Image storage (SkiaSharp)

**Files:**
- Create: `BestSecret.Storage` and `BestSecret.Storage.Implementation`, and add them to the slnx under `/Infrastructure/Storage/`.
- Test: `tests/BestSecret.Storage.Tests`, a new project. Test images are generated in code with SkiaSharp. One committed fixture, `Fixtures/orientation-6.jpg`, is a small JPEG with EXIF orientation 6 and a known width and height.

**Interfaces (Produces):**

Contracts in `BestSecret.Storage`:
- `StoredImageModel(string Key, int Width, int Height)`. Width and height are those of the largest stored file.
- `InvalidImageException(string message) : ValidationFailedException`, with the error key `files`.
- `IImageStore`:
  - `Task<StoredImageModel> SaveAsync(Stream content, string folder)`. `folder` is, for example, `products/{productId}`. It returns the key `{folder}/{imageId}` with a new v7 id.
  - `Task DeleteAsync(string key)`. It deletes all three sizes and ignores files that are missing.
  - `Task DeleteFolderAsync(string folder)`. It deletes recursively and ignores a missing folder.

Implementation in `BestSecret.Storage.Implementation`:
- `IImageProcessor` with `ProcessedImage Process(Stream content)`. `ProcessedImage` is an internal record of `(int Width, int Height, ImmutableList<ProcessedSize> Sizes)`, and `ProcessedSize(int TargetWidth, byte[] WebpBytes)`. It:
  - decodes with `SKCodec`;
  - rejects formats other than Jpeg/Png/Webp, and a null codec, with `"File is not a JPEG, PNG or WebP image."`;
  - rejects more than 40,000,000 pixels with `"Image is too large."`;
  - applies `EncodedOrigin`;
  - resizes to width `min(w, width)` keeping the aspect ratio, using high-quality sampling;
  - encodes WebP at quality 80.
- `ImageStore : IImageStore` writes `{root}/{key}-{w}.webp`. If any write fails, it deletes the files already written and rethrows.

**Size limits are not in Storage.** The 10 MB per-file limit and the 1–10 file count are checked by the API request (Task 8). Storage enforces only "decodable" and the pixel limit.

- [ ] **Step 1: Write the failing `ImageProcessorTests`.**
  - `Png_jpeg_and_webp_are_accepted`, a theory over 3 encodings of a 2000×1000 image: the sizes are 400, 800 and 1600 wide, with heights 200, 400 and 800.
  - `Small_original_is_not_upscaled`: a 300×150 image gives three sizes, each 300 wide.
  - `Text_bytes_are_rejected`: `"hello"` as bytes throws `InvalidImageException`.
  - `Empty_stream_is_rejected`
  - `Orientation_6_is_applied`: the fixture's stored width equals its original height.
  - `Output_is_webp`: the RIFF/WEBP header bytes are present.
- [ ] **Step 2: Write the failing `ImageStoreTests`** in a temp directory, with a real processor:
  - `Save_writes_three_files_and_returns_key`
  - `Delete_removes_all_sizes_and_ignores_missing`
  - `Delete_folder_removes_everything`
- [ ] **Step 3: Run and see RED.** Expected: FAIL.
- [ ] **Step 4: Implement, with `AddBestSecretStorage()` in Startup.** The root comes from `Storage:ImagesPath`; a relative path is resolved against `IHostEnvironment.ContentRootPath`. Inject the resolved root through a small `IImageRootProvider`, so `ImageStore` takes no configuration logic.
- [ ] **Step 5: Run the new tests and the full suite.** Expected: PASS.
- [ ] **Step 6: Commit** with title `Add image storage with WebP resizing`.

### Task 6: Admin product list, product detail, dashboard

**Files:**
- Products contracts:
  - `AdminProductFilterModel`, `AdminProductStatus`
  - `AdminProductListItemModel`, `AdminProductPageModel`
  - `AdminProductModel`
  - `DashboardModel`, `CategoryProductCountModel`
  - `IGetAdminProductPageQuery`, `IGetAdminProductQuery`, `IGetDashboardQuery`
- Products implementation:
  - the queries;
  - `ILikePatternEscaper` / `LikePatternEscaper`, extracted from `CatalogSqlBuilder.EscapeLike`, which now uses it, unchanged;
  - `IAdminProductSqlBuilder` / `AdminProductSqlBuilder`.
- API:
  - `Features/Admin/Products/AdminProductsController.cs`, with `Requests/GetAdminProductsRequest.cs`;
  - `Features/Admin/Dashboard/AdminDashboardController.cs`.
- Test: `BestSecret.Products.Tests`, plus `tests/BestSecret.Api.IntegrationTests/Admin/AdminProductReadTests.cs` and `AdminDashboardTests.cs`.

**Interfaces (Produces):**

Filter:
- `AdminProductStatus { All, Active, Inactive, NeedsAttention }`.
- `AdminProductFilterModel(string? Query, AdminProductStatus Status, Guid? CategoryId, string? AudienceCode, int Page, int PageSize)`.
  - `CategoryId` includes that category's subcategories.
  - `PageSize` is clamped to 1–100 and defaults to 25. `Page` is ≥ 1.

List:
- `AdminProductListItemModel(Guid Id, string Brand, string NameAz, string NameEn, string SlugAz, string SlugEn, string? ImageKey, bool IsActive, bool IsFeatured, bool IsBestSeller, bool IsNew, int VariantCount, decimal Price, decimal? SalePrice, bool InStock, bool NeedsAttention, DateTime UpdatedAt)`.
  - Price and sale price come from the default variant. `InStock` means any variant is in stock.
  - `NeedsAttention` = `NOT is_active AND (name_az = '' OR name_en = '' OR no categories OR no audiences)` (spec §7.7).
- `AdminProductPageModel(ImmutableList<AdminProductListItemModel> Items, int Page, int PageSize, int TotalCount)`.
- The list is sorted by `updated_at DESC, id`.

Editor:
- `AdminProductModel(Guid Id, string Brand, string NameAz, string NameEn, string SlugAz, string SlugEn, string? DescriptionAz, string? DescriptionEn, bool IsActive, bool IsFeatured, bool IsBestSeller, bool IsNew, int SortOrder, string? ExternalRef, ImmutableList<Guid> CategoryIds, ImmutableList<Guid> AudienceIds, ImmutableList<ProductVariantModel> Variants, ImmutableList<ProductImageModel> Images, DateTime UpdatedAt)`.
- Variants and images are ordered by `sort_order, id`. Inactive products are included.

Dashboard:
- `DashboardModel(int Products, int ActiveProducts, int DiscountedProducts, int FeaturedProducts, int OutOfStockProducts, int Categories, ImmutableList<CategoryProductCountModel> ProductsPerCategory)`. The counts cover all products, active or inactive:
  - `DiscountedProducts`: products with any variant that has a sale price.
  - `OutOfStockProducts`: products with no variant in stock.
- `CategoryProductCountModel(Guid Id, string NameAz, string NameEn, int ProductCount)`, for top-level categories ordered by `sort_order`. The count is the distinct products linked to the category or to its children.

**Endpoints:**

| Method | Route | Query or result |
|---|---|---|
| GET | `api/v1/admin/products` | query `q`, `status` (camelCase enum, default `all`), `categoryId`, `audience`, `page`, `pageSize` |
| GET | `api/v1/admin/products/{id}` | 404 when unknown; `IGetAdminProductQuery` returns null and the controller maps it |
| GET | `api/v1/admin/dashboard` | the dashboard model |

- [ ] **Step 1: Write the failing unit tests.**
  - `LikePatternEscaperTests`: `\`, `%` and `_` are escaped. Move the escaping rows from `CatalogSqlBuilderTests`.
  - `AdminProductSqlBuilderTests`, one test per filter fragment:
    - each status;
    - the category-with-children fragment;
    - the audience fragment;
    - search tokens through `ISearchTextBuilder.Tokens`, capped at 10.
- [ ] **Step 2: Write the failing integration tests.**
  - `AdminProductReadTests`, with seeds from `TestCatalog`, including an inactive draft that has one name and no category:
    - `List_includes_inactive_products`
    - `Needs_attention_filter_returns_only_incomplete_inactive_products`
    - `Search_finds_by_brand_and_name`
    - `Category_filter_includes_subcategories`
    - `Get_returns_full_editor_model_with_ids` (category ids, audience ids, variant order)
    - `Get_unknown_returns_404`
  - `AdminDashboardTests.Counts_match_seeded_catalog`, with a hand-built catalog:
    - 3 products: 1 inactive, 1 discounted, 1 out of stock;
    - 2 top-level categories, one of them with a child;
    - assert every number.
- [ ] **Step 3: Run and see RED.** Expected: FAIL.
- [ ] **Step 4: Implement.**
- [ ] **Step 5: Run the new tests and the full suite.** Expected: PASS.
- [ ] **Step 6: Commit** with title `Add admin product list, detail and dashboard`.

### Task 7: Admin product create, update, flags, delete

**Files:**
- Products contracts: `ProductFlagsModel`, `ISetProductFlagsCommand`, `IDeleteProductCommand`, `IRebuildProductSearchTextCommand`.
- Products implementation:
  - the commands;
  - `IProductSearchTextComposer` / `ProductSearchTextComposer`, extracted unchanged from `SaveProductCommand`. That command then uses it, and the rebuild command uses it too.
- API: in `AdminProductsController`, add POST, PUT, PATCH and DELETE, with `Requests/SaveProductRequest.cs`, `SaveVariantRequest.cs` and `SetProductFlagsRequest.cs`.
- Test: `BestSecret.Products.Tests`, `BestSecret.Api.Tests` (request validation), `tests/BestSecret.Api.IntegrationTests/Admin/AdminProductWriteTests.cs`, and the deferred multi-variant catalog fixtures in `CatalogTests`.

**Interfaces (Produces):**

Search-text composer:
- `IProductSearchTextComposer` with `string Compose(ProductSearchTextParts parts)`.
- `ProductSearchTextParts` is an internal record holding brand, both names, the category and parent-category names, and the variant volumes, colours and codes.
- It must produce exactly what `SaveProductCommand` produces today. Prove this by running every existing search test unchanged.

Rebuild:
- `IRebuildProductSearchTextCommand.ExecuteAsync(Guid categoryId)` returns `Task<int>`, the number of products rebuilt.
- It recomputes `search_text` for every product linked to the category or to its children, in one transaction.
- It is used by Tasks 9 and 10 through this contract.

Flags:
- `ProductFlagsModel(bool? IsActive, bool? IsFeatured, bool? IsBestSeller, bool? IsNew)`. Null leaves a flag unchanged.
- `ISetProductFlagsCommand.ExecuteAsync(Guid productId, ProductFlagsModel flags)`. Unknown id → `ProductNotFoundException`.
- When `IsActive` becomes true, it loads the product and runs the **same** rule-3 checks as `SaveProductValidator`'s active-only rules, with the same keys and messages, and throws `ProductValidationException` if they fail.

Delete:
- `IDeleteProductCommand.ExecuteAsync(Guid productId)`.
- It deletes the row (cascades remove variants, images, links), then calls `IImageStore.DeleteFolderAsync("products/{id}")`. Files go after the commit.

Requests:
- `SaveProductRequest` mirrors `SaveProductModel` with DataAnnotations:
  - `brand` required, max 100;
  - names max 200, and descriptions max 5000;
  - slugs optional, matching `^[a-z0-9]+(-[a-z0-9]+)*$`, max 80;
  - `externalRef` max 500;
  - `variants` required, 1–50 items.
- `IValidatableObject` rejects a null element in `variants`, `categoryIds` or `audienceIds`, with keys `variants`, `categoryIds` and `audienceIds`.
- `SaveVariantRequest`:
  - `price` in 0.01–99999999.99;
  - `salePrice` in 0–99999999.99;
  - `colorHex` matching `^#[0-9a-fA-F]{6}$`;
  - text fields max 100.

**Endpoints:**

| Method | Route | Result |
|---|---|---|
| POST | `api/v1/admin/products` | 201 with `{ id }` and `Location` set to the admin GET |
| PUT | `api/v1/admin/products/{id}` | 204; unknown id → 404 |
| PATCH | `api/v1/admin/products/{id}/flags` | 204 |
| DELETE | `api/v1/admin/products/{id}` | 204; unknown id → 404 |

- [ ] **Step 1: Write the failing unit tests.**
  - `ProductSearchTextComposerTests`: given parts produce the same string as the old inline code. Copy one expected value from an existing `SaveProductCommandTests` case.
  - `SetProductFlagsCommandTests`:
    - null fields are not written;
    - activating a complete product works;
    - activating a draft with an empty `nameEn` gives the `nameEn` error;
    - activating a draft with no categories gives the `categoryIds` error;
    - deactivating never validates.
  - `DeleteProductCommandTests`: commit happens before `DeleteFolderAsync("products/{id}")`, and an unknown id throws not-found with no file call.
  - `RebuildProductSearchTextCommandTests`: products from the category and its child are recomputed, and the count is returned.
  - `SaveProductRequestTests`: a null variant element gives the `variants` key, and a bad slug gives the `slugAz` key.
  - An integration test, `Bad_variant_hex_returns_400_with_nested_key`, checks that the key is `variants[0].colorHex`.
- [ ] **Step 2: Write the failing integration tests in `AdminProductWriteTests`.**
  - `Create_then_get_round_trips_all_fields`
  - `Create_invalid_returns_400_with_field_keys`: an active product with no category gives the `categoryIds` key.
  - `Update_keeps_variant_ids_and_replaces_links`
  - `Update_unknown_returns_404`
  - `Flags_toggle_featured`
  - `Activating_incomplete_draft_returns_400` (Review Focus 2)
  - `Delete_removes_product_and_its_image_folder`: create the folder `{imagesRoot}/products/{id}` with a dummy file first.
  - `Duplicate_slug_returns_400_slugAz`: the explicit slug is already taken.
- [ ] **Step 3: Add the deferred multi-variant catalog tests to `CatalogTests`.** Use a product with a default variant at 100, a second variant at 50, and a sale on the second variant only.
  - `PriceAsc_uses_default_variant_price`
  - `OnSale_matches_when_any_variant_is_on_sale`
  - `Max_discount_comes_from_any_variant`
- [ ] **Step 4: Run and see RED.** Expected: FAIL.
- [ ] **Step 5: Implement.**
- [ ] **Step 6: Run the new tests and the full suite.** Expected: PASS.
- [ ] **Step 7: Commit** with title `Add admin product create, update, flags and delete`.

### Task 8: Product images

**Files:**
- Products contracts:
  - `ProductImageOrderModel(Guid Id, string? AltAz, string? AltEn)`
  - `IAddProductImagesCommand`, `IReorderProductImagesCommand`, `IDeleteProductImageCommand`
- Products implementation: the three commands, with a reference to the `BestSecret.Storage` contracts.
- API: in `AdminProductsController`, add the image actions, with `Requests/UploadImagesRequest.cs` and `ReorderImagesRequest.cs`.
- Test: `BestSecret.Products.Tests`, `BestSecret.Api.Tests` (upload request validation), and `tests/BestSecret.Api.IntegrationTests/Admin/AdminProductImagesTests.cs`.

**Interfaces (Produces):**
- `IAddProductImagesCommand.ExecuteAsync(Guid productId, ImmutableList<Stream> files)` returns `Task<ImmutableList<ProductImageModel>>`.
  - Unknown product → not found, before any file is written.
  - Each file is saved through `IImageStore.SaveAsync(file, "products/{productId}")`. If any file fails, the files already saved are deleted and the `InvalidImageException` is rethrown.
  - Then one transaction inserts the rows with `sort_order` after the existing maximum. If the transaction fails, all new files are deleted.
- `IReorderProductImagesCommand.ExecuteAsync(Guid productId, ImmutableList<ProductImageOrderModel> images)`.
  - The ids must be exactly the product's image set, with no missing, extra or duplicate id. Otherwise it throws `ProductValidationException` with key `images` and message `"The list must contain each of the product's images exactly once."`
  - It sets `sort_order` to the list index and sets the alts, with each alt trimmed to max 200 characters and blank stored as null.
- `IDeleteProductImageCommand.ExecuteAsync(Guid productId, Guid imageId)`. It deletes the row, then `IImageStore.DeleteAsync(fileKey)` after the commit. An unknown product or image → not found, using a new `ProductImageNotFoundException : NotFoundException`.

**Request:** `UploadImagesRequest` is `[FromForm] List<IFormFile> Files`.
- 1–10 files. Each file must be 1 byte to 10,485,760 bytes.
- An error gives key `files` with messages `"Upload 1–10 files."` or `"Each file must be at most 10 MB."`
- The action has `[RequestSizeLimit(110_000_000)]` and `[RequestFormLimits(MultipartBodyLengthLimit = 110_000_000)]`.

**Endpoints:**

| Method | Route | Result |
|---|---|---|
| POST | `api/v1/admin/products/{id}/images` | 200 with the added images |
| PUT | `api/v1/admin/products/{id}/images/order` | body `[{ id, altAz, altEn }]`, 204 |
| DELETE | `api/v1/admin/products/{id}/images/{imageId}` | 204 |

- [ ] **Step 1: Write the failing unit tests.**
  - `AddProductImagesCommandTests`, with substituted `IImageStore` and transaction:
    - all files saved, then rows inserted, with sort order continuing after 2 existing images;
    - the second file invalid gives the first file's key deleted and no insert;
    - a DB failure deletes every saved key;
    - an unknown product gives no `SaveAsync` call.
  - `ReorderProductImagesCommandTests`: missing, extra or duplicate ids give the `images` error; a valid list writes the indexes and the trimmed alts.
  - `DeleteProductImageCommandTests`: delete happens after the commit; an unknown image gives not-found.
  - `UploadImagesRequestTests`: 0 files, 11 files, an empty file and an 11 MB file each give the `files` key.
- [ ] **Step 2: Write the failing integration tests in `AdminProductImagesTests`.** Generate the images with SkiaSharp in the test.
  - `Upload_two_images_creates_rows_and_files`: 6 files on disk.
  - `Upload_renamed_text_file_returns_400_and_writes_nothing` (Review Focus 3)
  - `Reorder_with_alts_then_public_detail_uses_new_order`: the public `by-slug` endpoint returns images in the new order.
  - `Delete_image_removes_files`
  - `Deleting_product_removes_uploaded_files`
- [ ] **Step 3: Run and see RED.** Expected: FAIL.
- [ ] **Step 4: Implement.**
- [ ] **Step 5: Run the new tests and the full suite.** Expected: PASS.
- [ ] **Step 6: Commit** with title `Add product image upload, reorder and delete`.

### Task 9: Admin categories — tree, detail, create, update

**Files:**
- Categories contracts:
  - `AdminCategoryNodeModel`, `AdminCategoryModel`, `UpdateCategoryModel`
  - `CategoryNotFoundException : NotFoundException`
  - `IGetAdminCategoryTreeQuery`, `IGetAdminCategoryQuery`, `IUpdateCategoryCommand`
- Modify: `CreateCategoryModel.SortOrder` becomes `int?`. Null means appended after the last sibling. Update `DevCatalogMapper`, `TestCatalog` and their tests.
- Modify: `BestSecret.Categories.Implementation.csproj` to reference the `BestSecret.Products` contracts, for the rebuild command.
- API: `Features/Admin/Categories/AdminCategoriesController.cs` and `Requests/`.
- Test: `BestSecret.Categories.Tests` and `tests/BestSecret.Api.IntegrationTests/Admin/AdminCategoriesTests.cs`.

**Interfaces (Produces):**
- `AdminCategoryNodeModel(Guid Id, Guid? ParentId, string NameAz, string NameEn, string SlugAz, string SlugEn, string? ImageKey, bool IsActive, int SortOrder, int ProductCount, ImmutableList<AdminCategoryNodeModel> Children)`.
  - It covers all categories, active or inactive, ordered by `sort_order, id`.
  - `ProductCount` counts all linked products, active or inactive.
- `AdminCategoryModel(Guid Id, Guid? ParentId, string NameAz, string NameEn, string SlugAz, string SlugEn, string? ImageKey, bool IsActive, int SortOrder)`.
- `UpdateCategoryModel(Guid? ParentId, string NameAz, string NameEn, string SlugAz, string SlugEn, bool IsActive)`.
- `IUpdateCategoryCommand.ExecuteAsync(Guid categoryId, UpdateCategoryModel model)`. Its errors:

  | Condition | Exception | Key and message |
  |---|---|---|
  | Unknown id | `CategoryNotFoundException` | — |
  | Name rules | the existing validator | as today |
  | Slug format (same regex as products) | `CategoryValidationException` | `slugAz` / `slugEn` |
  | Slug used by another category in either column | `CategoryValidationException` | `"This slug is already used."` |
  | Parent is itself, its own child, or has a parent | `CategoryValidationException` | `parentId`: `"Categories can be at most two levels deep."` |
  | The category has children and the new parent is not null | `CategoryValidationException` | `parentId`: `"A category with subcategories cannot become a subcategory."` |
  | Unknown parent | `CategoryValidationException` | `parentId`: `"Parent category does not exist."` |

  When the parent changes, the category is appended after the new siblings. After the commit, it calls `IRebuildProductSearchTextCommand.ExecuteAsync(categoryId)` if a name or the parent changed.

**Endpoints:**

| Method | Route | Result |
|---|---|---|
| GET | `api/v1/admin/categories` | the tree |
| GET | `api/v1/admin/categories/{id}` | the category, or 404 |
| POST | `api/v1/admin/categories` | body `{ parentId, nameAz, nameEn, isActive }`, 201 with `{ id }` |
| PUT | `api/v1/admin/categories/{id}` | 204 |

- [ ] **Step 1: Write the failing unit tests.**
  - `UpdateCategoryCommandTests`: every row of the error table, the append-on-move ordering, and that rebuild is called only when a name or parent changed.
  - `CreateCategoryCommandTests`: a null `SortOrder` appends after the max sibling.
  - The deferred items: the slug_az numeric suffix (`etirler-2`) and the 100-character name limit.
- [ ] **Step 2: Write the failing integration tests in `AdminCategoriesTests`.**
  - `Tree_includes_inactive_categories_with_counts`
  - `Create_appends_after_existing_siblings`
  - `Rename_rebuilds_product_search_text`: after renaming "Ətirlər" to "Parfümlər", `q=parfum` finds the product and `q=etir` does not (Review Focus 4).
  - `Move_under_own_child_returns_400`
  - `Move_under_subcategory_returns_400`
  - `Parent_with_children_cannot_become_child_returns_400`
  - `Edit_slug_then_public_category_filter_uses_new_slug`
  - `Category_counts_exclude_inactive_products`: the deferred public-endpoint test on `GET api/v1/categories`.
- [ ] **Step 3: Run and see RED.** Expected: FAIL.
- [ ] **Step 4: Implement.**
- [ ] **Step 5: Run the new tests and the full suite.** Expected: PASS.
- [ ] **Step 6: Commit** with title `Add admin category tree, create and update`.

### Task 10: Admin categories — delete, reorder, image

**Files:**
- Categories contracts:
  - `CategoryConflictException : ConflictException`
  - `IDeleteCategoryCommand`, `IReorderCategoriesCommand`, `ISetCategoryImageCommand`
- Implementation: these commands, with a reference to the `BestSecret.Storage` contracts.
- API: add the actions to `AdminCategoriesController`, with `Requests/ReorderCategoriesRequest.cs`.
- Test: `BestSecret.Categories.Tests` and `AdminCategoriesTests`, in new methods or a second class `AdminCategoryDeleteTests`.

**Interfaces (Produces):**

`IDeleteCategoryCommand.ExecuteAsync(Guid categoryId)`, in one transaction:
- **Subcategory:** product links move to the parent with `INSERT … SELECT … ON CONFLICT DO NOTHING`, then the row is deleted.
- **Top-level category:**
  1. If any **active** product has this category as its only category, it throws `CategoryConflictException("The category is the only category of {n} active products.", { productCount: n })`.
  2. Otherwise its children become top-level, appended after the existing top-level categories in their current order.
  3. Its links are removed and the row is deleted.
- **After the commit:**
  - `IImageStore.DeleteFolderAsync("categories/{id}")`;
  - `IRebuildProductSearchTextCommand` for the affected products. Rebuild through the parent's id for a subcategory, or for each former child for a top-level category.
- Unknown id → not found.

`IReorderCategoriesCommand.ExecuteAsync(Guid? parentId, ImmutableList<Guid> orderedIds)`:
- The ids must be exactly the children of `parentId`, or the top-level categories when it is null. Otherwise it throws `CategoryValidationException` with key `orderedIds`.
- `sort_order` is set to the list index.

`ISetCategoryImageCommand.ExecuteAsync(Guid categoryId, Stream file)` returns `Task<string>`, the new image key. The audience and banner image commands in Tasks 11 and 12 have the same signature.
- Unknown id → not found, before any write.
- It saves the new image to `categories/{id}` and updates `image_key`. After the commit it deletes the old key.
- If the database update fails, it deletes the new key.

**Endpoints:**

| Method | Route | Result |
|---|---|---|
| DELETE | `api/v1/admin/categories/{id}` | 204, 404 or 409 with `productCount` |
| PUT | `api/v1/admin/categories/order` | body `{ parentId, orderedIds }`, 204 |
| POST | `api/v1/admin/categories/{id}/image` | multipart, one file, 10 MB, 200 with `{ imageKey }` |

The single-file request validation reuses the upload rules, with a count of exactly 1.

- [ ] **Step 1: Write the failing unit tests:**
  - every delete branch, with the rebuild and folder deletion happening after the commit;
  - the reorder set check;
  - image replacement deleting the old key, and the new key deleted when the DB update fails.
- [ ] **Step 2: Write the failing integration tests.**
  - `Delete_subcategory_moves_product_links_to_parent`
  - `Delete_top_level_moves_children_up`
  - `Delete_top_level_only_category_of_active_product_returns_409_with_count` (Review Focus 4)
  - `Delete_top_level_only_category_of_inactive_draft_is_allowed`
  - `Reorder_siblings_changes_public_tree_order`
  - `Reorder_with_foreign_id_returns_400`
  - `Upload_category_image_sets_key_and_replacing_deletes_old_files`
- [ ] **Step 3: Run and see RED.** Expected: FAIL.
- [ ] **Step 4: Implement.**
- [ ] **Step 5: Run the new tests and the full suite.** Expected: PASS.
- [ ] **Step 6: Commit** with title `Add admin category delete, reorder and image`.

### Task 11: Admin audiences and store settings

**Files:**
- Audiences contracts:
  - `UpdateAudienceModel`, `AudienceNotFoundException`, `AudienceValidationException`
  - `IGetAudienceQuery`, `IUpdateAudienceCommand`, `ISetAudienceImageCommand`
- Settings contracts: `UpdateStoreSettingsModel`, `StoreSettingsValidationException`, `IUpdateStoreSettingsCommand`.
- Implementations, plus validators: `IAudienceValidator` and `IStoreSettingsValidator`.
- API:
  - `Features/Admin/Audiences/AdminAudiencesController.cs`
  - `Features/Admin/Settings/AdminSettingsController.cs`
  - their `Requests/`
- Test: `tests/BestSecret.Audiences.Tests` and `tests/BestSecret.Settings.Tests` (both new), plus `tests/BestSecret.Api.IntegrationTests/Admin/AdminAudiencesTests.cs` and `AdminSettingsTests.cs`.

**Interfaces (Produces):**

Audiences:
- `IGetAudienceQuery.QueryAsync(Guid id)` returns `Task<AudienceModel?>`.
- `UpdateAudienceModel(string NameAz, string NameEn, string? TaglineAz, string? TaglineEn)`.
  - Names are required and max 100. Taglines are max 200, and blank is stored as null.
  - The code and the slugs are never editable, because they are routes.
- `ISetAudienceImageCommand` follows the same pattern as the category image, with folder `audiences/{id}`.

Settings:
- `UpdateStoreSettingsModel(string WhatsappNumber, string? PhoneDisplay, string? Email, string? AddressAz, string? AddressEn, string? InstagramUrl, string? FacebookUrl, string? TiktokUrl)`. The currency stays `AZN` and is not editable.
- Validator rules:
  - `whatsappNumber`: digits only, 8–15, the same as the DB check. Message: `"Enter the number with country code, digits only, e.g. 994703408434."`
  - `email`: valid email or empty.
  - The three URLs: absolute `https://` or `http://`, or empty.
  - `phoneDisplay` max 30, addresses max 300.
  - Blank optional fields are stored as null.

**Endpoints:**

| Method | Route |
|---|---|
| GET | `api/v1/admin/audiences` (reuses `IGetAudiencesQuery`) |
| GET | `api/v1/admin/audiences/{id}` |
| PUT | `api/v1/admin/audiences/{id}` |
| POST | `api/v1/admin/audiences/{id}/image` |
| GET | `api/v1/admin/settings` |
| PUT | `api/v1/admin/settings` |

- [ ] **Step 1: Write the failing unit tests:**
  - both validators, with theory rows covering every rule;
  - the update commands: blank fields become null, and an unknown audience gives not-found;
  - the audience image command, in the same shape as Task 10's.
- [ ] **Step 2: Write the failing integration tests.**
  - `Update_audience_texts_shows_on_public_audiences`
  - `Audience_slug_cannot_change`: the request has no slug field, and the slug is unchanged after the PUT.
  - `Update_settings_then_public_settings_returns_new_whatsapp_number`
  - `Invalid_whatsapp_number_returns_400_with_key`: `+994 70 …` with spaces gives the `whatsappNumber` key.
  - `Upload_audience_image_sets_key`
- [ ] **Step 3: Run and see RED.** Expected: FAIL.
- [ ] **Step 4: Implement.**
- [ ] **Step 5: Run the new tests and the full suite.** Expected: PASS.
- [ ] **Step 6: Commit** with title `Add admin audiences and store settings`.

### Task 12: Admin banners, docs

**Files:**
- Settings contracts:
  - `AdminBannerModel`, `SaveBannerModel`
  - `BannerNotFoundException`, `BannerValidationException`
  - `IGetAdminBannersQuery`, `IGetAdminBannerQuery`
  - `ISaveBannerCommand`, `IDeleteBannerCommand`, `ISetBannerImageCommand`
- Settings implementation, with `IBannerValidator`.
- API: `Features/Admin/Banners/AdminBannersController.cs` and `Requests/`.
- Docs:
  - `AGENTS.md`: in Layout, add the Admins and Storage projects and the new test projects. In Commands, add the env vars `JWT__SIGNINGKEY`, `ADMIN__USERNAME`, `ADMIN__PASSWORD`, `STORAGE__IMAGESPATH`, and the dev login `admin` / `<password from .env>`.
  - `docs/superpowers/plans/2026-12-20-plan-1-followups.md`: add the Plan 5 forwarded-headers note.
  - `docs/superpowers/plans/2026-12-20-best-secret-roadmap.md`: mark Plan 2 written.
- Test: `BestSecret.Settings.Tests` and `tests/BestSecret.Api.IntegrationTests/Admin/AdminBannersTests.cs`.

**Interfaces (Produces):**
- `AdminBannerModel(Guid Id, int SortOrder, bool IsActive, string? TitleAz, string? TitleEn, string? SubtitleAz, string? SubtitleEn, string? ButtonTextAz, string? ButtonTextEn, string? LinkUrl, string? ImageKey)`. It includes inactive banners and banners without an image, ordered by `sort_order, created_at, id`, the same order as public.
- `SaveBannerModel(int SortOrder, bool IsActive, string? TitleAz, string? TitleEn, string? SubtitleAz, string? SubtitleEn, string? ButtonTextAz, string? ButtonTextEn, string? LinkUrl)`. Validator rules:
  - titles max 150, subtitles max 300, button texts max 50;
  - `linkUrl` is either a site-relative path starting with `/` but not `//`, or an absolute `https://` URL, max 500;
  - blank fields are stored as null.
- `ISaveBannerCommand.ExecuteAsync(Guid? bannerId, SaveBannerModel model)` returns `Task<Guid>`. A null id creates; an unknown id gives not-found.
- `IDeleteBannerCommand.ExecuteAsync(Guid bannerId)` deletes the row, then the folder `banners/{id}` after the commit.
- `ISetBannerImageCommand` follows the same pattern as Task 10, with folder `banners/{id}`.

**Endpoints:**

| Method | Route | Result |
|---|---|---|
| GET | `api/v1/admin/banners` | list |
| GET | `api/v1/admin/banners/{id}` | banner or 404 |
| POST | `api/v1/admin/banners` | 201 |
| PUT | `api/v1/admin/banners/{id}` | 204 |
| DELETE | `api/v1/admin/banners/{id}` | 204 |
| POST | `api/v1/admin/banners/{id}/image` | image |

- [ ] **Step 1: Write the failing unit tests:**
  - `BannerValidatorTests` (`/kateqoriya/x` ✓, `https://x.az` ✓, `//evil.com` ✗, `javascript:alert(1)` ✗);
  - the save, delete and image commands.
- [ ] **Step 2: Write the failing integration tests.**
  - `Banner_without_image_is_hidden_publicly_until_image_uploaded`
  - `Inactive_banner_is_hidden_publicly`
  - `Delete_banner_removes_files`
  - `Protocol_relative_link_returns_400`
- [ ] **Step 3: Run and see RED.** Expected: FAIL.
- [ ] **Step 4: Implement, then update the docs.**
- [ ] **Step 5: Verify everything.**
  - `dotnet build backend/BestSecret.slnx -warnaserror`: 0 warnings.
  - `dotnet test backend/BestSecret.slnx`: all pass.
  - The static grep and the one-type-per-file check are clean.
  - `AdminRoutesRequireAuthTests` lists every route added in Tasks 3–12.
- [ ] **Step 6: Manual check.**
  1. Start the dev database: `docker compose --env-file .env -f deploy/docker-compose.dev.yml up -d`.
  2. Run the API in Development.
  3. Log in at Scalar, or with curl over `http://localhost:5080`. Browsers accept `Secure` cookies on localhost; with curl, use the cookie jar.
  4. Upload a JPEG to a dev product, then confirm the three `.webp` files exist under `backend/src/BestSecret.Api/data/images/products/{id}/`.
  5. Stop the API process you started.
- [ ] **Step 7: Commit** with title `Add admin banners and document admin setup`.
