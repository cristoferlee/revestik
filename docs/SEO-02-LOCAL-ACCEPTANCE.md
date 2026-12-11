# SEO-02 — Commercial indexing candidate: local acceptance

**Evidence date:** 2026-12-10 (Costa Rica, UTC−06:00).
**Scope:** SEO-02A through SEO-02E, including the SEO-02D.1 test-fixture correction; SEO-02F documentation package.
**Status:** SEO-02A–02E COMPLETED locally. SEO-02F documentation prepared; owner must verify the applied package and scope before local closure. **Not deployed, not commercially enabled.**

## 1. Release boundary and provenance

The approved candidate extends the existing unified ASP.NET Core host, public SSR website and SQL-authoritative catalog with gated commercial indexing. It does not authorize commercial launch, changes to production configuration, Git commits/pushes, artifact publication, Azure deployment, DNS, public authentication, business data or database migrations. SEO-02 contains no schema or settings-file changes. The owner must authorize subsequent release gates separately.

The reference documentation was retrieved at Git commit `7e9eecb0e586051a960c1ed3c43ce4b9f8ed8459` (`docs: update README for production release and professional portfolio`), whose parent is `372bf21c3b5d4a73d484aeffd6e68e126fb7721f`. The connector could not resolve `docs/production-launch` by name, but the exact commit was available. All six original documents were verified against their Git blob SHAs. This is a reference base, not a fresh read of the owner's local HEAD. The owner reported the 14-file working-tree scope on that branch and verified the source manifest before and after the regression. Confirm the actual HEAD and base documents locally before applying or staging this package.

The December 8 README records owner-reported production verification: a healthy active revision receiving 100% of traffic, 60/60 migrations, 76/76 focused legal-hotfix tests and four legal routes with `noindex`. It is historical production evidence, not an SEO-02 deployment or an independent live audit. The earlier FINAL-UX-10D baseline was 1,718/1,718 xUnit tests and 9/9 JavaScript scenarios; see [FINAL-UX-10-RELEASE-READINESS.md](FINAL-UX-10-RELEASE-READINESS.md). SEO-02E did not repeat the JavaScript suite.

| Release state | Evidence |
| --- | --- |
| Implemented | Approved cumulative source/test packages SEO-02A–02D.1 |
| Locally verified | Owner's focused builds/tests, exact 14-file manifest, full Release TRX and diagnostic files |
| Documentation | Prepared from exact reference documents; local application/verification pending |
| Git synchronization / CI | Not performed or independently verified for this candidate |
| Published image / deployment | Not performed for SEO-02 |
| Commercial activation / search submission | Not performed or authorized |

## 2. Scope and behavior

| Phase | Locally accepted implementation |
| --- | --- |
| SEO-02A | Immutable, fail-closed commercial indexing prerequisites (`PublicSeoIndexingConfiguration`) |
| SEO-02B | Coordinated HTTP and HTML indexing policy using verified SSR content and canonical origin |
| SEO-02C | Conditional robots/sitemap discovery, existing SQL-backed source, two-hour process-local cache and safe mutation invalidation |
| SEO-02D | Narrow public-image eligibility and commercial robots allowances; multilingual metadata integration checks |
| SEO-02D.1 | One-line test fixture correction for `public-catalog/active` path; no functional or assertion change |
| SEO-02E | One unfiltered Release regression with SQL and memory diagnostics |
| SEO-02F | Documentation only; no additional build/regression required solely for Markdown |

Commercial indexing requires actual Production environment, `PublicSite:IndexingEnabled=true` and validated `PublicSite:BaseUrl=https://revestikcr.com`, plus the appropriate request/response boundary. Ordinary Development remains prelaunch. These are required settings for a future approved activation, not an instruction to set them now. The host-scoped configuration is immutable; use a separately approved rollout for changes.

| Surface | Prelaunch | Eligible commercial request (unified host) |
| --- | --- | --- |
| Verified public HTML | Blocking `X-Robots-Tag: noindex`; existing HTML directives | Single `index,follow` meta; no blocking HTTP directive |
| Editor/authenticated/private/error/unsupported HTML | Existing protections | Non-indexable; retain authorization and applicable private/no-store controls |
| Verified public media | Noindex | No blocking HTTP directive only for reviewed endpoint identity, approved request boundary, valid response metadata |
| `/robots.txt` | 200; no sitemap reference | 200; approved public image allowances and configured sitemap URL, without SQL |
| `/sitemap.xml` | 404 without source generation | 200 XML; 503 and Retry-After 60 for unavailable/discarded generation |
| `/api/health` | SQL-independent | SQL-independent, unchanged |

The standalone public host without a sitemap source retains prelaunch discovery (robots without sitemap and sitemap 404). Other non-commercial hosts also fail closed. The sitemap remains a discovery XML response, not an indexable content page. Robots directives are not access controls.

Existing canonical, hreflang, Open Graph and JSON-LD builders are reused. Spanish is `x-default`; explicitly verified translations are reciprocal, while fallback-only languages are not promoted. No private inventory, fabricated offers, reviews or new commercial facts are added. SQL remains authoritative; the sitemap includes six editorial pages and eligible dynamic detail URLs with at most five associated images each, not arbitrary filter/session URLs. It does not inspect every image file on disk during sitemap generation; the media endpoints enforce existing visibility and active-file access when requested. A missing backing file still requires content/operational repair.

Image eligibility is based on exact reviewed anonymous endpoint metadata, canonical paths, approved HTTPS origin, anonymous GET/HEAD, successful HTTP 200, permitted MIME and positive content length up to 5 MiB, without Content-Disposition or a blocking existing robots directive. The policy does not decode bytes again. The allowlist includes `/media/catalog/{id}`, `/api/public/catalog/images/{id}`, `/api/public/projects/images/{id}`, Home/Finishes hero proxy and public API slot routes (1–3), `/media/home-solutions`, `/api/public/site/home-sections/solutions/media`, and `/api/public/site/solutions-sections/hero/media` (the reviewed single `v` query is permitted). Catalog GIF responses may be eligible; other audited media are JPEG, PNG or WebP. Administration, staged media and private documents are not added to this allowlist.

The sitemap cache is process-local, expires after two hours, and uses a generation gate plus mutation generation counter/leases. Relevant API mutations invalidate before write and discard overlapping generation results. Failed writes invalidate conservatively; regeneration is demand-driven, not periodic. The existing Home output cache keeps its successful-mutation eviction. Direct SQL writes or multiple serving processes are outside the shared invalidation contract. See [ARCHITECTURE.md](ARCHITECTURE.md), [SECURITY.md](SECURITY.md) and [OPERATIONS.md](OPERATIONS.md).

## 3. Local verification history

The following are owner-reported focused results, including repetitions across phases; do not add these counts to the full-suite total.

| Phase | Release build | Focused verification |
| --- | ---: | --- |
| 02A | 74 s | 26/26 in 3.9 s |
| 02B | 47.2 s | 72/72 in 9.0 s; regression 130/130 in 106.6 s |
| 02C | 49.1 s | Discovery 29/29 in 11.1 s; SQL 4/4 in 46.6 s |
| 02D / 02D.1 | 39.0 s (corrected build) | Initial commercial run 110/112 (two HTTP 500 test-fixture failures); corrected commercial run 112/112 in 13.3 s; regression 204/204 in 15.7 s |
| 02E | Reused existing Release build | Full unfiltered regression: 1,859/1,859 in 15 min 13 s |

The two SEO-02D failures were resolved by the approved test-only storage path correction. The expected test-only sitemap generation error was exercised by a passing discovery test; it is not a production incident. The corrected full-suite result contains no remaining failed cases.

## 4. Integrated regression evidence (SEO-02E)

The five supplied evidence files were reopened and parsed. `SEO-02E.trx` contains 1,859 distinct test IDs and 1,859 individual `Passed` results. Its counters agree with `regression.log` (1,859 passed, 0 failed, 0 skipped). All 1,859 were executed; zero not-executed, aborted, timed-out or error results. The log reports 15 min 13 s test duration; TRX start 12:23:17.884 and finish 12:38:35.662 local time span about 15 min 18 s including runner overhead. Do not conflate the two timings.

The run used the existing Release assembly, `--no-build --no-restore`, no test filter, VSTest 18.0.1 and the documented `xUnit.MaxParallelThreads=2` / `xUnit.ParallelAlgorithm=conservative` arguments. The fixture used `REVESTIK_SQL_USE_MIGRATIONS=0` and recorded diagnostic output outside the repository. Compared with the historical 1,718-test run, the total increased by 141 (+8.21%); this is a count comparison across different candidates, not proof that every difference is a new SEO test. The seven new SEO test classes account for 139 cases in this TRX.

| New SEO test class | Passed |
| --- | ---: |
| `PublicSeoIndexingConfigurationTests` | 26 |
| `PublicSeoCommercialPolicyTests` | 30 |
| `PublicSeoCommercialHostingTests` | 65 |
| `PublicSeoCommercialDiscoveryTests` | 14 |
| `PublicSeoCommercialDiscoveryApiTests` | 1 |
| `PublicSeoSitemapInvalidationSqlTests` | 1 |
| `PublicSeoCommercialImagePolicyTests` | 2 |

### SQL fixture evidence

| Operation | Count | Total (s) | Mean (s) | Max (s) | Failures |
| --- | ---: | ---: | ---: | ---: | ---: |
| ContainerStart | 1 | 16.112 | 16.112 | 16.112 | 0 |
| EnsureContainerStarted | 93 | 51.869 | 0.558 | 26.035 | 0 |
| TemplateMigrate | 1 | 20.199 | 20.199 | 20.199 | 0 |
| TemplateBackup | 1 | 0.230 | 0.230 | 0.230 | 0 |
| CopyRestore | 93 | 101.615 | 1.093 | 2.427 | 0 |
| EnsureDeleted | 93 | 11.781 | 0.127 | 0.485 | 0 |

There was one container start, one disposable template migration and backup, 93 restores and 93 cleanups. The restore and cleanup fixture-ID sets match exactly. Timings may overlap (including nested startup timing); sums are not elapsed suite duration. No business database migration is implied.

### Sitemap SQL evidence

Four `SEO_SITEMAP_IMAGE_SQL_READS: 3` markers were recovered from the TRX; they were not printed in the console log with the TRX logger. All four SQL integration tests passed:

| Test | Duration (ms) | Result |
| --- | ---: | --- |
| `OverlappingWrites_DiscardInFlightGeneration_AndRefreshOnlyOnDemand` | 854.1 | Passed |
| `Sitemap_ConcurrentRequestsShareOneGeneration` | 57.8 | Passed |
| `Sitemap_UsesPublishedCatalogAndVerifiedTranslations` | 661.3 | Passed |
| `Sitemap_UsesPublishedProjectsWithCover` | 698.1 | Passed |

The existing integration coverage asserts one generation shared by concurrent requests and no new reads on warm cache hits, and the new test exercises overlapping mutation invalidation and regeneration on demand. These results demonstrate the tested SQL query contract; they do not measure production traffic, cloud capacity or actual live SQL cost.

### Memory and resource evidence

78 Windows samples and 75 samples per Docker container were recorded. Values below use MiB for the PowerShell `WorkingSet64 / 1MB` measurements. Docker memory is reported in GiB/MiB.

| Resource | Mean | Maximum observed |
| --- | ---: | ---: |
| Combined .NET/testhost working sets (MiB) | 2,781.52 | 4,701.33 |
| WSL working sets (MiB) | 1,625.52 | 3,362.65 |
| Matching .NET process count | 3.49 | 7.00 |
| SQL Server memory | Not required | 1.509 GiB (19.73% of reported 7.646 GiB limit) |
| SQL Server CPU | 17.35% | 144.69% |
| Ryuk memory | 10.52 MiB | 10.52 MiB |

Sampling provides observed maxima, not exact peaks. The .NET sum includes matching processes outside the test host; WSL includes virtualized workloads and may include other processes. Initial WSL samples can be zero when the process is absent. Do not add SQL Server memory to WSL memory or equate these measurements with managed heap usage. Docker CPU may exceed 100% across cores. No exhaustion or infrastructure failure was observed in the supplied records; this is not proof of leak freedom or a production capacity assessment. No controlled like-for-like timing/memory baseline was supplied for a performance improvement claim.

## 5. Candidate manifest: 14 source/test files

The five ZIPs were inspected and layered in order: `REVESTIK-SEO-02A.zip`, `REVESTIK-SEO-02B.zip`, `REVESTIK-SEO-02C.zip`, `REVESTIK-SEO-02D.zip`, `REVESTIK-SEO-02D.1.zip`. All archive CRC checks passed. Later packages supersede only matching file paths. The resulting normalized source manifest equals the owner's pre-/post-regression verification. Seven tracked source files are modified and seven source/test files are new. No migration, settings, deployment or generated artifact is part of the scope.

Normalization: read UTF-8 text (discard optional BOM), replace CRLF with LF, preserve all other text and final newline, calculate SHA-256 on UTF-8 bytes. Sort paths ordinally as shown below. The combined SHA-256 is calculated on UTF-8 of `path=UPPERCASE_SHA256` lines joined by LF with no trailing separator.

**Combined source manifest:**

```text
9F9AB5BBBF3BA4E36674414F463CB7C9F20426DA9DA112C4964ED661C69F55BD
```

| Repository-relative path | Status | Normalized SHA-256 |
| --- | --- | --- |
| `src/Revestik.Api/Program.cs` | Modified | `CA295EC0B171856E6A0B181253902B4028CD02DE6C7DA26FAAB253570368C8E3` |
| `src/Revestik.Api/Services/PublicSeoSitemapService.cs` | Modified | `394C5A77E71B9C8DA24E90E58622480C4DC539BF02F102C5612CC9A2449F7B45` |
| `src/Revestik.Public/Components/App.razor` | Modified | `07AD0A8128CCB17C9A150D862723A6A78C6367E5E7C737E39260EEB2711BB23B` |
| `src/Revestik.Public/Components/Pages/PublicSeoLinks.razor` | Modified | `EEA1C4927FDC0C7BDD018AD91B9B3E52358728E1ADC87F712A3CE66AE72CE652` |
| `src/Revestik.Public/Hosting/IPublicSeoSitemapSource.cs` | New | `4D41CA947354634A7068AA5D6BE0AA23522D24FAB1B22DBC16665CFE2451319C` |
| `src/Revestik.Public/Hosting/PublicSeoDiscovery.cs` | Modified | `5715E01E536EBA203D15B284B9527569C0CC22473428148E4430EBC64133B451` |
| `src/Revestik.Public/Hosting/PublicSeoIndexingConfiguration.cs` | New | `3FCDF35A20CEACCF04DA228CC01FC3C4CF10069C023284C32C45B48805E4EE37` |
| `src/Revestik.Public/Hosting/PublicSeoPolicy.cs` | Modified | `CBD562346FE7890A3D6F850AD8227B37ECDDD4C9BDB751287F9BBEB6BBD1F264` |
| `src/Revestik.Public/Hosting/PublicSiteHostingExtensions.cs` | Modified | `D3BA6C2CC31FFE9754FC27294A9B60FCA5F9BC20F448912706C7C9FC79353CF8` |
| `tests/Revestik.Api.Tests/Hosting/PublicSeoCommercialDiscoveryTests.cs` | New | `91ED30DA0CC440A38F25FDCA1271D2EA27C20A128BB002DB5731714CF1583FF9` |
| `tests/Revestik.Api.Tests/Hosting/PublicSeoCommercialImagePolicyTests.cs` | New | `EEB48DA9485E0D835A1D4A8A7332671C7CCD10F91A498262C8BBCB378B6B77F9` |
| `tests/Revestik.Api.Tests/Hosting/PublicSeoCommercialPolicyTests.cs` | New | `F66E020BE560498FF209F36A6B023B1F48D75C32AE89C502409BAD2127716720` |
| `tests/Revestik.Api.Tests/Hosting/PublicSeoIndexingConfigurationTests.cs` | New | `3BDC61AC6919E09EBFAE411FC603B11C88EA6BA48A2C7F0C91A570ACC3291790` |
| `tests/Revestik.Api.Tests/Hosting/PublicSeoSitemapInvalidationSqlTests.cs` | New | `21382FE132C0B604DDFEBC1E4C01CDF868886F127B5162635166B3B308104049` |

## 6. Documentation scope and local acceptance

SEO-02F changes six existing Markdown files and adds this checkpoint. The intended combined working tree has 21 paths (13 tracked modifications, 8 new files) if the reference base and preceding 14-file scope are unchanged. The original Git blob SHAs below identify the exact document bases; they are not normalized SHA-256 values. Verify local documents before replacing them. Do not overwrite intervening work or stage unrelated files.

| Existing document | Reference Git blob SHA-1 |
| --- | --- |
| `AGENTS.md` | `3957da156e69a72b42c4e9a83f38e68b8715ad76` |
| `README.md` | `9f7f6d5d980ae8a41528e4df2f33fb9497538daa` |
| `docs/ARCHITECTURE.md` | `156cec4cbc31f7a684148d68ac9bc04d84e3d54a` |
| `docs/SECURITY.md` | `2ade74bdaf5928116c3dabdd61a6b705e8a22e98` |
| `docs/DEVELOPMENT.md` | `e03aea9ff7fbac4b2cb53ddbb3b628452d786462` |
| `docs/OPERATIONS.md` | `438becf9f143c19fa3443ab9c88303592b35dd27` |
| `docs/SEO-02-LOCAL-ACCEPTANCE.md` | New; no reference blob |

Business rules, roadmap, historical checkpoints and accepted ADRs remain unchanged. No new domain rule, persistent publication layer or infrastructure decision is introduced. The reference files were reconstructed with matching Git blob hashes before scoped edits; the documentation archive contains Markdown only.

Local acceptance requires checking the six reference documents for unexpected changes before extraction, confirming the new checkpoint did not already exist, checking the exact 21-file scope and `git diff --check`, and revalidating the 14-file normalized source manifest. Review the documentation diff; Git's LF/CRLF warnings are not whitespace errors. Do not repeat the integrated regression merely because these Markdown files changed. Once those checks pass, SEO-02F can be marked COMPLETED in the handoff; retain the dated evidence boundary.

## 7. Evidence fingerprints

The following raw-file SHA-256 values identify the supplied evidence. Retain these files outside Git; they may contain test output, local paths or diagnostic data and are not part of the release package.

| Evidence file | Bytes | Raw SHA-256 |
| --- | ---: | --- |
| `SEO-02E.trx` | 2682648 | `7896ABA21053F67D401E5ADCF335B480DB61BD11FD13C6F0B2806CED7A1114DB` |
| `regression.log` | 948 | `200E806ABBE7F8A0F560CC038E3E27D3E2E5078152B2B7F37E95B1F5A6F4703A` |
| `sql-timings.csv` | 21131 | `C0A28D542ADDE4CB7ADA06D56D7E0E3A6BAEAA571D36DFBA4E9438C7427124F7` |
| `memory.csv` | 4372 | `D24D8F69B7A6132AD74DBADBD1A82366A5B7BDC1DF856ED26E33CF0D1C9D992F` |
| `docker-stats.log` | 46576 | `1757605CCA711EA557E0FA461EEED483CD1637CA7931ED027AB2AC4B9C9B2797` |

## 8. Remaining approval gates

1. Owner applies and verifies the documentation-only package against the exact local source manifest; close SEO-02F locally.
2. Separately approve scoped Git synchronization, CI and exact candidate SHA. No blanket staging.
3. Separately approve artifact construction, target-specific readiness and deployment with indexing disabled. Verify production identity, migration history, storage, authentication, ingress, health, traffic, media and noindex/discovery boundaries; retain a compatible rollback artifact. No schema migration is implied by SEO-02.
4. Separately approve commercial activation after verifying content, translations, image availability, legal and public release readiness. Confirm effective settings and all serving revisions. Follow the ordered smoke/rollback gates in [OPERATIONS.md](OPERATIONS.md). Search-engine sitemap submission and any other publication actions require their own approved scope.

The current candidate is locally verified, not a statement of production health or a guarantee of search ranking, crawl timing, availability, security certification or recovery readiness. Stop at local documentation acceptance pending the next explicit owner approval.
