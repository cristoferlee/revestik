# Local development and verification

## Prerequisites

- .NET 10 SDK and Git.
- SQL Server suitable for EF Core development and integration testing.
- Docker Desktop/WSL2, or an equivalent Docker environment, for Testcontainers-backed tests.
- Windows PowerShell is the established local workflow.
- Local Google OAuth credentials and any other integration credentials needed for the features being exercised. Keep secrets in user secrets or another approved secure configuration mechanism; never commit them.

## Solution layout

Revestik is one .NET 10 modular-monolith solution with four application projects:

| Project | Local responsibility |
| --- | --- |
| `src/Revestik.Api` | Main ASP.NET Core host, Minimal APIs, Identity, domain services, persistence, integrations, and unified site hosting |
| `src/Revestik.Client` | Authenticated administration built with Blazor WebAssembly, served under `/administracion` by the API host |
| `src/Revestik.Public` | Customer-facing Razor Components site using server-side rendering and selected interactive server components |
| `src/Revestik.Shared` | Shared request/response contracts and application DTOs; not EF Core entities |

`tests/Revestik.Api.Tests` is the separate automated test project. `Revestik.Public` also contains a standalone development entry point, but **running Client, Public, and API as three simultaneous processes is no longer the standard workflow**.

## Build

From the repository root:

```powershell
cd C:\Projects\Revestik
dotnet tool restore
dotnet restore Revestik.sln
dotnet build Revestik.sln --configuration Release --no-restore
```

## Run locally: one API process

In the normal development workflow, start **only** the API host. For the verified local SQLEXPRESS environment, after a successful Release build, use this local-only command. Confirm the local instance and database before running; never substitute a production connection. The public login flag is a Development override and does not change administrative login or production configuration:

```powershell
cd C:\Projects\Revestik
dotnet run `
    --project .\src\Revestik.Api\Revestik.Api.csproj `
    --configuration Release `
    --no-build `
    --launch-profile https `
    -- `
    --environment Development `
    '--ConnectionStrings:RevestikDatabase=Server=lpc:.\SQLEXPRESS;Database=RevestikDb;Trusted_Connection=True;TrustServerCertificate=True;Connect Timeout=10;' `
    --Authentication:PublicGoogleLoginEnabled=true
```

The checked-in `src/Revestik.Api/Properties/launchSettings.json` declares:

| Local address | Purpose |
| --- | --- |
| `https://localhost:7126/` | Unified ASP.NET Core host and public-site routes |
| `https://localhost:7126/administracion/` | Administrative Blazor WebAssembly application |
| `https://localhost:7126/administracion/login` | Administrative Google OAuth login screen |
| `https://localhost:7126/api/health` | SQL-independent liveness endpoint |
| `https://localhost:7126/es` | Spanish public home during local development |
| `https://localhost:7126/es/acabados` | Spanish public finishes/products page |
| `http://localhost:5029` | Additional HTTP listener from the API `https` launch profile; HTTPS is preferred |

On 2026-11-26 the owner verified that the public root redirects to `/es` and returns HTTP 200. Anonymous reachability is not formal commercial launch approval; indexing and public authentication changes require separate approval. The unified host serves administration at `/administracion`.

The older standalone launch profiles for `Revestik.Client` (`https://localhost:7081`, `http://localhost:5181`) and the optional standalone `Revestik.Public` entry point remain relevant only to explicitly scoped diagnostics or integration testing. They must not be presented as mandatory processes in the normal local setup. The public SSR reader uses the configured `PublicCatalog:ApiBaseUrl`, defaulting to `https://localhost:7126/` in Development and a loopback API origin in the unified production host. Check effective local configuration and registered OAuth redirect URIs if authentication or catalog requests fail; do not change CORS, cookies, callback URLs, or production secrets simply to work around a local mismatch.

## Tests

Run the automated suite from the repository root:

```powershell
dotnet test Revestik.sln --configuration Release
```

Or target the API test project:

```powershell
dotnet test tests/Revestik.Api.Tests/Revestik.Api.Tests.csproj
```

Example focused authentication regression:

```powershell
dotnet test tests/Revestik.Api.Tests/Revestik.Api.Tests.csproj --filter "FullyQualifiedName~Authentication"
```

For a separately approved full local regression, stop the application, use local Docker, build Release once and run without filters using the existing shared SQL fixture:

```powershell
dotnet test .\tests\Revestik.Api.Tests\Revestik.Api.Tests.csproj `
    --configuration Release --no-build --no-restore `
    --verbosity minimal `
    -- xUnit.MaxParallelThreads=2 xUnit.ParallelAlgorithm=conservative
node .\tests\Revestik.Api.Tests\PublicCart\public-cart-guest.spec.cjs
```

The 10D and SEO-02E runs used `REVESTIK_SQL_USE_MIGRATIONS=0` and a `REVESTIK_SQL_TIMINGS_PATH` outside Git to record template/restore operations. Test databases are isolated from the local business database. Preserve existing SQL memory limits and avoid unnecessary fixture initialization. Restore temporary environment overrides after the run. Do not repeat an accepted full regression solely for Markdown changes. SEO-02E passed 1,859/1,859 Release tests in 15 min 13 s on 2026-12-10, using two conservative xUnit workers and the existing Release build. The separate JavaScript evidence remains the earlier 10D run.

CI restores/builds/tests and verifies published administrative assets. The owner reported 1,409/1,409 Release regression tests and successful CI for `68638b8` on 2026-11-25. These are historical results, not a new test execution. SQL/Testcontainers readiness may affect tests.

### SEO candidate verification

Normal Development startup remains prelaunch even if a commercial flag is supplied. Commercial behavior is exercised by isolated Production-mode test hosts with a test-only approved origin (`https://revestikcr.com`), not by changing the developer's hosts file, live DNS, or Azure settings. Keep the ordinary local business database separate from test fixtures. The optional standalone host must fail closed for sitemap discovery without a registered source.

For a future approved focused regression after a source change, reuse an up-to-date Release build and run only the relevant class filters. Examples (not a request to repeat the accepted SEO-02E run):

```powershell
dotnet test .\tests\Revestik.Api.Tests\Revestik.Api.Tests.csproj `
    --configuration Release --no-build --no-restore `
    --filter "FullyQualifiedName~PublicSeoCommercial|FullyQualifiedName~PublicSeoIndexingConfigurationTests|FullyQualifiedName~PublicSeoDiscoveryTests" `
    --verbosity minimal
```

`PublicSeoSitemapSqlTests` and `PublicSeoSitemapInvalidationSqlTests` require the existing disposable SQL Server fixture; do not start SQL for pure metadata/policy tests. Capture TRX and SQL timing diagnostics outside Git; restore temporary environment overrides. With a TRX logger, xUnit diagnostic output may appear only in the TRX. Check `SEO_SITEMAP_IMAGE_SQL_READS` there before treating missing console markers as a failed measurement. The approved integrated run and normalized source manifest are recorded in the [SEO-02 acceptance record](SEO-02-LOCAL-ACCEPTANCE.md). Local test success does not authorize activation.

## Database and migrations

EF Core migrations must be reviewed for schema and data impact, database target, deployment order, and recoverability. In particular, `20261104230000_ConsolidateSharedProductTaxonomy` consolidates previously separate taxonomy data and deliberately does **not** support an automatic down migration; applying it to a populated production database requires a separately approved data review and a verified backup/recovery plan. `20261109194500_AllowFinishesHeroSlots` extends page-hero storage to include the Acabados slots. Do not infer that either migration is applied to Azure merely because its file exists in `main` or tests pass. Never point local migration commands at production without explicit authorization.

## Public site and visual editor status

Public pages and inline editing were locally accepted through FINAL-UX-10D (1,718/1,718 xUnit and 9/9 JavaScript). Later owner-reported production evidence is recorded in the README. SEO-02 deployment and commercial activation remain outstanding; see the [FINAL-UX-10 release record](FINAL-UX-10-RELEASE-READINESS.md). Administrative editing requires an authenticated `Administrator`; presentation intent never grants authorization. The legacy administrative iframe editor and message bridge were retired in commit `9cbd7d4`; the independent PDF preview iframe is not part of that cleanup.

## Contribution and change control

Read [AGENTS.md](../AGENTS.md) and follow **INVESTIGATE → PLAN → APPROVE → IMPLEMENT → VERIFY → STOP**. Check `git status -sb` before editing. Preserve unrelated local changes. Use scoped staging rather than `git add .` or `git add -A`; never commit private storage, backups, tokens, generated artifacts, or secrets. Commits, pushes, database migrations, and deployments require separate approval.

## Troubleshooting

Capture exact URL, HTTP status, sanitized logs, Git SHA and reproduction steps. Distinguish application defects from database availability, external integrations, expired Identity sessions, stale assets or local configuration. The 2026-11-26 production record used provisioned S0, not Serverless auto-pause; verify the actual live SKU before any cost or capacity conclusion. `/api/health/database` is Administrator-only; `/api/health` does not query SQL. Verify live image and smoke evidence before deployment claims.
