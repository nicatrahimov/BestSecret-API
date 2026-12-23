# Plan 5 — Import, deployment, and end-to-end tests

1. **Catalog import — implemented and verified locally.** The import uses the same product save and validation as the admin. It matches category keys through their generated slugs and products by `externalRef`. A PostgreSQL test confirmed that dry runs make no writes and re-imports preserve product and variant IDs.
2. **Deployment — implemented and verified locally.** The [deployment guide](../../../deploy/README.md) covers separate API and SSR images, production Compose, Caddy routing, persistent volumes, nightly backups, and restore. A disposable Compose stack served the bilingual storefront, authenticated an admin and served an uploaded WebP over HTTPS. A scheduled backup passed its checksums and restored the matching database row and image.
3. **End-to-end verification — implemented and verified locally.** Four Playwright tests passed against the production Compose stack through Caddy. They cover AZ/EN search and language switching, mobile navigation, checkout with a fresh price and stock validation and the exact WhatsApp message, and admin upload and publication of a photo in both languages. The [GitHub Actions workflow](../../../.github/workflows/e2e.yml) runs the same suite against a fresh stack on pull requests and pushes to `master`.

## Run the catalog import

From the repository root, pass an absolute path to the catalog JSON described in [spec §7.7](../specs/2026-12-20-best-secret-platform-design.md#77-catalog-import-designers-call).

```powershell
$catalog = (Resolve-Path -LiteralPath './catalog.json').Path
$env:ASPNETCORE_ENVIRONMENT = 'Development'
dotnet run --project backend/src/BestSecret.Api --no-launch-profile -- import $catalog --dry-run
dotnet run --project backend/src/BestSecret.Api --no-launch-profile -- import $catalog
```

For another environment set `Database__ConnectionString` and `Storage__ImagesPath`. The command runs without starting the API, admin seeding, or the development catalog seeder.

- Dry run reads the current catalog and checks rows, planned category links and image URL syntax. It works against a fresh PostgreSQL database and makes no database, image or report writes. It does not fetch image content.
- Apply runs migrations and writes `<catalog.json>.report.json` alongside the input. Both modes print counts and return exit code 1 when there are row errors. The apply command continues past invalid rows and saves valid ones. The exit code is 0 when all rows are accepted and 2 for invalid command syntax.
- A product missing a translation, category, audience or valid regular price stays inactive and appears under **Needs attention**. Invalid-priced variants are skipped and reported. An invalid sale price is dropped so the valid regular price can be kept.
- A change to the image URL list replaces the imported images in the product transaction and preserves manually uploaded images. Each product can import up to 10 images. Each download has a 10 MB size limit and a 20-second timeout. Changing or removing a manually managed image does not trigger a download on the next import.
