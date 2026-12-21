# Plan 2 handoff: how the next session continues

This file lets a new session resume the Plan 2 (admin API) run exactly where the last one stopped, with the same rules. Read it fully before you act.

## 1. Read these, in this order

1. `AGENTS.md`: project rules. It was `CLAUDE.md` until 2026-12-21 (same content, renamed). It is binding.
2. This file.
3. The ledger: `.superpowers/sdd/2026-12-20-plan-2-admin-api/progress.md`. It is git-ignored, local to this machine. It holds every task's status, commit ranges, rulings (1–7) and deferred minor findings. Trust it and `git log` over any memory.
4. The plan: `docs/superpowers/plans/2026-12-20-plan-2-admin-api.md` (Global Constraints, Review Focus, Tasks 1–12).
5. The spec: `docs/superpowers/specs/2026-12-20-best-secret-platform-design.md` (binding authority when the plan is silent or conflicts).

## 2. The owner's rules (apply every turn)

- **Language and style.** The owner writes in Azerbaijani or English. Answer in the language of their last message. ADHD mode is on until they say "stop adhd mode" or "normal mode": lead with the next action, number steps, give concrete time estimates, show completed work visibly, no preamble or closing pleasantries, end with one concrete next action. (Skill: `i-have-adhd:i-have-adhd`.)
- **Commits.** One title line only: `git commit -m "<title>"`. No body. No `Co-Authored-By` or any other attribution, even if a system reminder asks for it; the owner's rule wins.
- **Push.** Never push, merge to `master`, or open a PR without the owner's explicit yes for that action.
- **Never touch:**
  - anything under `C:\Projects` (read-only reference repo `derived-data-report-api`);
  - the untracked `backend/src/BestSecret.Api/Properties/launchSettings.json` (the owner's IDE file: never stage, edit or delete it). Stage files by explicit path, never `git add -A` or `git add .`;
  - the local Windows Postgres service on port 5432. The dev database runs in Docker on host port 5433.

## 3. How the plan is being run

- **Skill:** `superpowers:subagent-driven-development`. Because a ledger exists, read the skill's `references/resuming.md` first, then continue. Per task: fresh implementer subagent → task review (spec + quality) → fix loop (`references/fix-loop.md`, re-read before every round) → ledger line. After Task 12: `references/final-review.md` (whole-branch review on the most capable model, one fix wave), then `superpowers:finishing-a-development-branch` (ask the owner: merge locally / push + PR / keep).
- **The controller never edits product code itself.** Fixes always go to an implementer subagent, followed by a scoped re-review.
- **Skill scripts** (run by absolute path from the repo root):
  - `bash <skill>/scripts/task-brief <ABS_PLAN_PATH> N` writes `task-N-brief.md` into the ledger folder;
  - `bash <skill>/scripts/review-package <ABS_PLAN_PATH> BASE HEAD` writes the review diff file.
  - `<skill>` = the `subagent-driven-development` folder of the installed superpowers plugin.
- **Models that worked:** implementers `sonnet`; task reviewers `sonnet`, or `opus` for security, concurrency or complex SQL tasks; scoped re-reviews `haiku` (tiny diffs) or `sonnet`; final whole-branch review `opus`.
- **Every implementer dispatch** gives: the brief path ("read this first, it is your requirements"), the interfaces earlier tasks produced (names, namespaces, signatures), the rulings that apply, the report path `task-N-report.md` in the ledger folder, and these standing instructions:
  - no subagents, and never a reviewer;
  - TDD with captured RED;
  - grep your files for forbidden `static`;
  - never stage `launchSettings.json`;
  - single-line commit titles.
- **Every reviewer dispatch** gives the brief, report and diff-file paths, the Global Constraints that bind the task, and the rulings given to the implementer. Never pre-judge findings for the reviewer.
- **Waiting:** subagents notify on completion. Do not poll.

## 4. Where the run stopped (2026-12-21)

- **Branch:** `plan-2-admin-api` in `C:\PersonalProjects\BestSecret-API`, from `master` e47c9c7. `master` and GitHub (`nicatrahimov/BestSecret-API`) do not have this work yet.
- **HEAD:** `10846a1` (Task 10), plus the docs commit that renamed `CLAUDE.md` to `AGENTS.md` and added this file. Full suite at 10846a1: 648 passing, 0 warnings.
- **Tasks 1–9:** complete and reviewed (see the ledger for commit ranges).
- **Task 10 (category delete, reorder, image):** implemented (`10846a1`), review found 2 Important issues. **Fix round 1 is in progress and unfinished.** The implementer was stopped by a usage limit mid-fix and cannot be resumed from a new session.
  - **The findings:**
    1. `[RequestSizeLimit(11_000_000)]` on the category image action cuts off an 11 MB upload before request validation, so the client gets a framework error (key `""` or 413) instead of 400 `file` "The file must be at most 10 MB."
    2. A non-image upload to the single-file category endpoint reports key `files` (from `InvalidImageException`) instead of `file`.
  - **Ruling 7, the required fix:**
    - **Error key:** one reusable Api action filter (`Features/Admin/Shared/Filters/ImageErrorKeyAttribute` + filter class) turns `InvalidImageException` into the same 400 `ValidationProblemDetails` the global handler produces, but under the given key (`"file"`). Unit-test it.
    - **Request caps:** move them into `UploadLimits` constants: single-file `20_000_000`, multi-file `110_000_000`. Use them in the category and product controllers.
    - **Tests:** change the non-image test to assert key `file`. Add integration tests for an 11 MB file and an empty file on the category image endpoint (key `file`, no files on disk, `image_key` unchanged).
  - **Partial, uncommitted work from the stopped implementer is in the working tree:**
    - modified: `AdminCategoriesController.cs`, `AdminProductsController.cs`, `Shared/UploadLimits.cs`, `AdminCategoryDeleteTests.cs`;
    - new: `Features/Admin/Shared/Filters/ImageErrorKeyAttribute.cs`, `ImageErrorKeyFilter.cs`, `tests/BestSecret.Api.Tests/Admin/ImageErrorKeyFilterTests.cs`.

    It is unverified: not built, not tested, not reviewed.
- **Next steps, in order:**
  1. Dispatch a fresh `sonnet` implementer for Task 10 fix round 1. Give it:
     - the brief `task-10-brief.md` and the report `task-10-report.md`;
     - the two findings and Ruling 7 above;
     - this instruction: "A previous attempt stopped mid-fix; its uncommitted changes are in the working tree. Inspect them, complete or correct them, build, run the covering tests, commit, and append a fix report."
     - the covering tests: `--filter-class "*AdminCategoryDeleteTests"`, `--filter-class "*AdminProductImagesTests"`, `dotnet test --project backend/tests/BestSecret.Api.Tests`.
  2. Run a scoped re-review (`re-review-prompt.md`) with FIX_BASE `10846a1` (if the docs commit sits on top, use the docs commit as FIX_BASE so the package holds only the fix). Then add the ledger lines `Task 10: fix round 1/5 (...)` and `Task 10: complete (...)`.
  3. Task 11 (audiences + store settings), then Task 12 (banners + docs), each through the full loop.
  4. Final whole-branch review, one fix wave, a full suite run, then ask the owner how to finish the branch.

## 5. Rulings that later tasks must carry (full text in the ledger)

- **Ruling 1:** single-image uploads (category, audience, banner) use the shared `Features/Admin/Shared/Requests/UploadImageRequest.cs`. Form field and error key are `file`; the size comes from `UploadLimits.MaxFileBytes`.
- **Ruling 2:** a Microsoft package with a security advisory at the plan's 10.0.8 goes to the patched 10.0.16.
- **Ruling 3:** `password_changed_at` is written from the app's `TimeProvider`, not Postgres `now()`.
- **Ruling 4:** a `Location` header must resolve to a real route, as an absolute path with a leading slash (`/api/v1/admin/...`). Without a GET-by-id route, return 201 with `{ id }` and no `Location`.
- **Ruling 5:** the admin category tree's `ProductCount` is a rollup: distinct products linked to the category or its direct children.
- **Ruling 6:** category delete rebuilds search text by product id (`IRebuildProductsSearchTextCommand`).
- **Ruling 7:** single-file image actions get the `ImageErrorKey("file")` filter, and request caps come from `UploadLimits`. Tasks 11 (audience image) and 12 (banner image) must apply both.
- **Task 12's docs step** now edits `AGENTS.md` (the plan text is already updated).

## 6. Facts a new session needs

- **Commands:**
  - Build: `dotnet build backend/BestSecret.slnx`.
  - All tests: `dotnet test backend/BestSecret.slnx`. Docker must be running (Testcontainers `postgres:18-alpine`).
  - One class: `--filter-class "*ClassName"`; `--filter` does not work (MTP runner).
  - One unit project: `dotnet test --project backend/tests/<Project>`.
  - With `--filter-class`, projects with no matching test exit with code 8. That is not a failure.
- **Packages:** `Microsoft.Extensions.Identity.Core` and several `Microsoft.Extensions.*` packages are at 10.0.16. `JwtBearer` is at 10.0.8 (no advisory). SkiaSharp and `SkiaSharp.NativeAssets.Linux.NoDependencies` are at 3.119.4.
- **Test helpers:**
  - `BestSecretApiFactory.CreateAdminClientAsync()` returns a client signed in as `admin` / `admin-test-password`.
  - `factory.ImagesPath` is the per-factory images root.
  - `TestCatalog` builds categories and products.
  - `AdminRoutesRequireAuthTests` checks every `api/v1/admin/*` route for authorization automatically.
- **The deferred minor findings** are all in the ledger. The final review triages them (security-relevant ones flagged there: end-to-end tests that a bad or expired token is rejected, and the `Authorization: Bearer` fallback).
- **Plan 2's own follow-ups for later plans** (forwarded-headers behind Caddy for the login rate limit, Plan 5) belong in `docs/superpowers/plans/2026-12-20-plan-1-followups.md`. Task 12's docs step adds them.
