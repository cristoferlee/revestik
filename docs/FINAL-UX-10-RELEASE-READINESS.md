# REVESTIK — FINAL-UX-10 release readiness

**Date:** 2026-12-08  
**Candidate parent:** `9d4757d1d2a5ecca40b12109ff3582ef8a2eb64b`  
**Status:** local redesign accepted through 10D; 10E documentation package prepared, installation and manifest verification pending. **Not committed, pushed, deployed or commercially launched.**

## 1. Scope and disposition

The owner approved a documentation-only closure. FINAL-UX-01–09 completed Home, Finishes, product details, Projects, case studies, Solutions, About, Contact, cart and development registration preview. No functional changes are included in 10E. The public login is enabled in the agreed local RUN command; administrative login and business rules remain unchanged. See [DESIGN.md](DESIGN.md), [DEVELOPMENT.md](DEVELOPMENT.md) and [SECURITY.md](SECURITY.md). The original Home plan and November closure plan are historical rationale, not repeated work orders.

| Gate | Local disposition | Evidence level |
| --- | --- | --- |
| 10A integrity | COMPLETED: 37/37 paths, 35 SHA-256, two Git blobs; four unchanged commercial assets; 29 modified and eight untracked; zero unexpected issues | Owner terminal log, 2026-12-08 |
| 10B functionality | COMPLETED: 16/16 manual scenarios, including real Google sign-in and guest import, consent, cart, PDF, WhatsApp draft, editor gating and three-language detail navigation; 21/21 public routes and 6/6 HTTP boundaries | Owner manual report and HTTP terminal output |
| 10B focused suites | Owner reported all passed and maximum individual test time 12 s; focused TRX and current SQL recheck output not supplied | Owner report; 10D supersedes focused automated evidence for the candidate |
| 10C performance | CLOSED — NO CHANGE: sequential local HTTP, media diagnostics and isolated cache/idle checks | Owner terminal logs and media diagnosis; no load/production certification |
| 10D regression | COMPLETED: 1,718/1,718 xUnit, 9/9 JavaScript, SQL fixture PASS, 37 unchanged source hashes | Owner terminal log, 2026-12-08 |
| 10E documentation | Package prepared; verify local install before closure | Documentation-only review and package integrity |

No production configuration or data was inspected or modified in 10E. Prior production evidence is dated 2026-11-26: revision `ca-revestik-prod--hotfix-sql-68638b8`, source `68638b8118c9583662a85599736031eea080b365`, 58 migrations, SQL Standard S0, ACA 0.5 vCPU / 1 GiB / one replica. This is not evidence of today's live SKU, revision, traffic, credentials, backup policy or schema. Verify actual target under separate authorization; do not infer Serverless or S0 from development measurements.

## 2. Final local verification evidence

- 10D Release build wall time: 22.12 s. Runner: 1,718 total, executed and passed; 0 failed, 0 not executed; runner duration 984.4 s; regression wall time 986.15 s (16.44 min). Two conservative xUnit workers, shared SQL template, no filter and no automatic retry. JavaScript 9/9. The historical 1,714-test run at 916.4 s is not a controlled comparison (runner duration increased approximately 7.4%).
- SQL fixture: one container start (22.64 s), one template migration (12.55 s), one backup (0.22 s), 92 restores (99.12 s cumulative, 1.077 s mean), 92 deletion operations (11.37 s cumulative). EnsureContainerStarted: 92 calls, 33.21 s cumulative including waiting. These overlapping operation totals are not additive wall time. All 279 recorded outcomes passed in the supplied timing CSV.
- Observed individual maximum sampled working sets: testhost 4,476.38 MiB, vmmemWSL 3,250.45 MiB, dotnet 140.14 MiB. These are not simultaneous totals or deployed app memory. The 19.771 s multipage mixed-currency PDF test was the slowest; no assertion changes or further test optimizations are justified for this release.
- 10C: 73 sequential HTTP requests, 55 HTTP 200 and 18 expected media 404, no 429/5xx. Warm SSR route medians 3.65–23.76 ms (three samples each); API peak working set 272.68 MiB, final 269.35 MiB, final private memory 158.82 MiB. Final idle CPU 0.02% of logical system capacity. These are Windows-local measurements without real browser resource loading, Internet latency, sustained concurrency or Linux capacity tests.
- Initial idle interval had 89 recorded EF commands and 46 internal requests; log paths were consistent with navigation. Exact initiating client and interval attribution were not established. Valid isolated repeat with live health preflight showed zero EF commands/internal requests over 60 seconds. Four primed JSON endpoints (home sections, home hero, featured products and Solutions sections) each returned five HTTP 200 responses with zero recorded EF commands or internal requests. Liveness returned 3/3 HTTP 200 with zero EF commands. Do not infer long-term inactivity or SQL auto-pause from these observations.
- Media IDs 19, 20 and 21: records visible, physical files absent locally; IDs 24 and 27 matched recorded file sizes and returned 200. Owner identified the missing local files as historical development damage, not redesign defects. The 30 requests produced 60 EF commands; no data or file repair was performed. Production file availability is not verified.
- 10B HTTP gates: anonymous cart and admin Solutions API 401; unknown API 404; sitemap 404; robots 200; liveness 200. All 21 main public routes returned 200 with locale, login, single H1, editor exclusion and noindex assertions in the provided script. Real Google OAuth acceptance is local; production OAuth, role checks, legal and accessibility review remain independent. The optional Hacienda real-XML scenario was not independently confirmed exercised; do not infer it from zero skipped tests.

Evidence retention: owner local `Downloads/REVESTIK-10D/20261208-172307/` contains the 10D execution log, TRX, source before/after manifests, test durations, SQL timing and sampled resource CSVs according to the execution procedure. 10A/10C terminal outputs and the S3.1 migration evidence were supplied separately. Do not commit raw logs, customer data, XML, media, secrets, backup files or private paths containing sensitive content. Preserve evidence privately. The 10E input includes the five CSV files: before/after manifests are byte-identical; all 37 SHA-256 values match the actual input files; the summary and all 1,718 individual result rows agree; all 279 SQL timing rows report Success. The original TRX, JavaScript log and sampled resource CSV were not supplied in the input ZIP; those metrics rely on the supplied terminal summaries. No new regression was run for documentation changes.

## 3. Local schema evidence and production migration gate

On 2026-12-05, the separately approved local SQL target `lpc:.\SQLEXPRESS`, database `RevestikDb`, shared-memory transport, moved from 58 to 60 migrations. Seven targeted SQL tests passed (120.1 s). A checksum-verified local backup was retained before both migrations; a restore of that backup was not performed. The recorded comparison preserved three cart rows and two Solutions rows, including the recorded row-version data. This is local evidence only.

| Migration | Up / risk | Down / recovery boundary |
| --- | --- | --- |
| 59 — `20261126193723_UseNonClusteredPublicCartPrimaryKey` (already in parent commit) | Drop and recreate the `PublicCartItems` primary key on `(UserId, ProductId)` as nonclustered. Preserve uniqueness, FK and quantity invariants. Assess DDL locks and data/index prerequisites on target. | Down blocks if combined key byte length exceeds 900. Do not automatically revert or delete cart rows. |
| 60 — `20261204200000_ExpandPublicSolutionsApplications` (candidate) | Replace `CK_PublicSolutionsSections_Key` with nine allowed keys: `hero`, `approach`, `applications`, `interior-flooring`, `exterior-flooring`, `walls-facades`, `kitchen-furniture`, `stone-surfaces`, `cta`. No row insertion/deletion in Up. | Down blocks when new keys contain saved content. Never delete editorial data to force rollback. |

The snapshot and configuration were updated locally; migrations were also exercised in the test database template during 10D. Before any production migration, confirm the exact history, schema and pending migration IDs from the authorized live target. If not the expected sequence, STOP and investigate. Generate/review target-specific SQL from the exact candidate and confirmed migration boundaries; no automatic migration on deploy. Capture protected pre-change row counts, integrity checks and coordinated database/media backups with tested recovery. Do not blindly apply 59/60 to any target or assume all earlier migrations are present. Verify preservation of data, FK/unique/check constraints, nonclustered PK, all nine allowed keys, unchanged unrelated hero constraints and exact applied history after each separately approved step.

## 4. Ordered production readiness and deployment strategy (plan only)

Each gate needs separate owner authorization for any external or state-changing action. No command in this document authorizes a release.

| Gate | Required evidence and action after approval | Stop condition |
| --- | --- | --- |
| R1 — Local candidate | Install docs only with the exact preflight, verify 48 paths and final hashes, confirm 35 functional paths unchanged and four preserved assets; scoped diff and secret scan without exposing secret values. | Unexpected path/hash, staged change, secret or missing evidence. |
| R2 — Git synchronization | The supplied `ci.yml` runs on pushes/PRs to main and manual dispatch; `container-build.yml` is manual dispatch only and publishes SHA-tagged images to GHCR. Neither supplied workflow deploys Azure. Recheck actual remote workflows, external integrations and environment approvals BEFORE push; push can trigger CI or other external automation. Approve exact staged manifest, commit and push separately; verify local/remote SHA. If auto-deploy is possible, do not push until separately authorized and safely gated. | Unexpected trigger, scope, commit or remote divergence. |
| R3 — CI and artifact | Confirm CI for exact candidate commit (Ubuntu, .NET 10, restore/build/test/publish and hosted WASM assets; no explicit JS step in supplied CI); inspect publish output including administrative WASM and public static assets, Linux QuestPDF and SkiaSharp natives; record immutable image digest and build identity. Do not repeat local 10D only because docs changed. CI run is an independent release gate. | Failed CI, wrong artifact or missing runtime dependencies. |
| R4 — Target and recovery | Under read-only production audit approval, verify subscription/tenant/resource, SQL tier/schema, ACA traffic/revision, storage mount, secrets references, OAuth/DP configuration, effective auth flags, noindex, rate limits and monitoring. Confirm usable SQL PITR/export and file backup/restore; verify RPO/RTO and backup age. Test representative Linux near-limit media uploads at actual approved capacity in an isolated environment. | Unknown target, backup/restore gap, missing file, unsafe overlapping revisions, insufficient capacity. |
| R5 — Schema | Under explicit migration approval, coordinate write/worker quiescence and reviewed target-specific scripts. Apply only actually pending authorized migrations in order; verify each before continuing. No reset, automatic Down, or unreviewed schema update. | Data mismatch, lock/timeout, unexpected schema or migration failure. |
| R6 — Rollout | Under separate deployment approval, deploy exact reviewed digest; avoid simultaneous mutating workers on shared storage. Verify readiness, logs, secrets/volume continuity and compatible rollback revision before moving traffic. Keep prior revision/digest recovery evidence. | Unhealthy revision, incompatibility, 5xx or authorization breach. |
| R7 — Production smoke | Verify liveness independently from administrator-only SQL diagnostic; 21 localized routes and known valid/missing media; protected APIs, editor/CSRF, administrative OAuth and restricted business workflows with approved test data. Check public account flags and sign-in only in approved configuration. Verify PDF/WhatsApp draft, noindex, robots and sitemap gate; monitor resource usage and SQL activity. | Regression, unexpected public access, data exposure, broken media on launch-critical content or inconsistent schema. |
| R8 — Commercial launch | Owner and appropriate reviewers approve actual content, privacy/cookies/terms, accessibility, media, public login/registration and indexing separately; preserve session-version controls. Approve and verify any configuration/indexing rollout. | Unapproved legal/launch or effective configuration mismatch. |

### Artifact and revision notes

The supplied Dockerfile publishes the unified API on the .NET 10 SDK image, copies the publish output to the .NET 10 ASP.NET runtime image, listens on port 8080 in Production and runs as `APP_UID`. It does not apply database migrations. Confirm the exact Linux runtime, non-root mount permissions, native dependencies, current registry/pull identity and immutable digest before rollout. The supplied container workflow targets GHCR, not necessarily the live registry; do not assume the historical Azure registry or revision settings from this file. A new package build or manual workflow dispatch requires separate authorization.

### Recovery and rollback

Stop traffic promotion and mutating jobs on failure. Preserve logs and diagnostics without secrets. If database and file formats remain compatible, request authorization to restore traffic to a known healthy image/revision with matching configuration, storage and both legacy GUID and GUID.webp support. Do not blindly return to an older revision that deletes active orphan files or cannot read new keys. Process-local media locks and Gmail coordination do not cover overlapping revisions. If schema/data/format compatibility is not established, keep the system in an approved maintenance posture and escalate to coordinated SQL and file restore from tested backups with owner approval. A SQL restore alone cannot recover media or external side effects. Do not delete new Solutions content or cart rows to satisfy Down guards. Verify authentication, storage, data integrity, traffic, migration history and smoke checks after recovery. Record the decision, time, revision, digest, migration state and incident outcome. The earlier BACPAC local restore was recorded on 2026-11-26; current target PITR and file recovery have not been tested by 10E. No restoration is authorized by this plan.

## 5. Non-blocking maintenance backlog and remaining limits

- Consider combining catalog image lookup and visibility validation into one SQL query; theoretical target 60 to 30 commands for the same 30 requests, not a verified reduction. Preserve publication rules, file safety, security and SQL tests. No implementation approved. Negative caching, streaming, JavaScript lifecycle changes and SSR architecture changes are deferred; do not add them solely for historical local missing files.
- Local missing media: repair/replace only via a separate authorized data/media workflow; verify production media before release. No automatic deletion or repair.
- Testhost memory and slow tests: future evidence-driven investigation; preserve assertions and fixture isolation. No additional full regression for the same source merely to tune timings.
- Production operational readiness, exact Linux image/capacity and restore proof, legal content review, accessibility beyond available local evidence, actual OAuth/security configuration and indexing remain explicit gates, not completed features. No independent penetration test, legal certification, long-term leak test or cost guarantee is implied.

## 6. Exact proposed release manifest

Parent and local tracking checkpoint: `9d4757d1d2a5ecca40b12109ff3582ef8a2eb64b`. Before 10E: 37 changed paths (29 M, eight ??). After verified installation of this package: **48 paths (39 M, nine ??)**, consisting of 35 functional/test paths preserved from 10D and thirteen Markdown paths. No staged files. `M` means modified tracked file, `??` means untracked. All paths are repository-relative. SHA256 means raw bytes; GitBlob means Git blob hash with repository path filters. All 35 functional/test path hashes below are SHA256 from the 10D CSV and independently matched against this input ZIP. The four preserved commercial asset Git blob values are historical 10A evidence, not files supplied in this ZIP; verify them locally. Check all of these before staging or release; this is not blanket staging authorization.

### Functional and test paths — unchanged from 10D

| Status | Method | Path | Expected hash |
| --- | --- | --- | --- |
| M | SHA256 | `src/Revestik.Api/Data/Configurations/PublicCatalog/PublicSolutionsSectionConfiguration.cs` | `2892042274A7B8C36F2A3896BD2037168D9996F0A1744942CD29A6DC20EA1DE5` |
| ?? | SHA256 | `src/Revestik.Api/Data/Migrations/20261204200000_ExpandPublicSolutionsApplications.cs` | `BD4D1A256A67DB96DA18CA6EA451E5876E084363AF99ECD8E684D495496872EF` |
| M | SHA256 | `src/Revestik.Api/Data/Migrations/RevestikDbContextModelSnapshot.cs` | `AD2B14C10BC84B51247FCE191CF333659608E86A5DD962743B808B3E097B07AC` |
| M | SHA256 | `src/Revestik.Api/Endpoints/PublicCatalog/PublicSolutionsSectionEndpoints.cs` | `21EB641D0CD7B2FF4A69B2C9C27469A393CA55D5FFE743D78D2B412194F99518` |
| M | SHA256 | `src/Revestik.Public/Components/App.razor` | `75CC935E664717CF6F8E82774CD1AB779B014E0F6AAE4750F341A5C3654F2028` |
| M | SHA256 | `src/Revestik.Public/Components/Editor/PublicInlineEditor.razor` | `299D54B8244FE72596E0C88AED8F6E9887CD1CB783154CCF50831C4FBB8DC0E4` |
| M | SHA256 | `src/Revestik.Public/Components/Layout/PublicAccountControls.razor` | `7AE46706CB8F093D8416B76EC6DDE50E6EC0CE900AD59196385759CE88A0B41F` |
| M | SHA256 | `src/Revestik.Public/Components/Layout/PublicLayout.razor` | `02A6AB6C9448DFCE87E553F829610CE4E430D193DE66C1FC0242F24050599227` |
| M | SHA256 | `src/Revestik.Public/Components/Pages/About.razor` | `F516274423B01D0437419DDD3EF3CEE24445B88489DAB508554E01490DEC9744` |
| M | SHA256 | `src/Revestik.Public/Components/Pages/Contact.razor` | `F0F053672A70C3659CFCFC4E6E68CDC5DF77F4D778382C64641F7468838279D2` |
| M | SHA256 | `src/Revestik.Public/Components/Pages/Finishes.razor` | `5A4EC5392EE5DD4232E5D2F2F35FB7D61B2B1EB9895C5029935814A4185F59CC` |
| M | SHA256 | `src/Revestik.Public/Components/Pages/Legal/PublicRegistrationPreview.razor` | `7D86E3EACF8F781EC19A65C5FEB1D5E1A00C83D6B254A31CEB242E8A45916333` |
| M | SHA256 | `src/Revestik.Public/Components/Pages/ProjectDetail.razor` | `54038AB43399D8C9C693CDFA739947C9DD754916E3924E4B6DC66F4E16B58A96` |
| M | SHA256 | `src/Revestik.Public/Components/Pages/ProjectGallery.razor` | `8E2A04F7DFF32E179080BBF5DC65F934E63FC4B8E01C6E12A3CE8EBD02FBAD53` |
| M | SHA256 | `src/Revestik.Public/Components/Pages/PublicCart.razor` | `5FB276B8817B54E07ED3B30DD6D1B7AFB0964BB1E651FD4894E550FA2D296964` |
| M | SHA256 | `src/Revestik.Public/Components/Pages/PublicProductDetail.razor` | `DF1575BFB3DDC31A8FE64C2EC967C383317540E86B3BD8AA6A84B8B59C403FC0` |
| M | SHA256 | `src/Revestik.Public/Components/Pages/Solutions.razor` | `E383962B8F6482CAF23A95861B89C0D0B945737420D44E70A4CCA1D0478D0307` |
| M | SHA256 | `src/Revestik.Public/Components/Shared/EditorialHero.razor` | `32DA465FB5857286440E907C8046EFEF197A384D5575EB11C797E1BC5ADB2138` |
| M | SHA256 | `src/Revestik.Public/wwwroot/css/catalog.css` | `80DE9FEA43CA0D5F13DAACE837BC921980D7143ABBBEDAAC26021E1CDBDB9023` |
| ?? | SHA256 | `src/Revestik.Public/wwwroot/css/public-about.css` | `5B723B88E8C0168D479684485E9231FD5739657E46EBED0C70A150D1398CF29B` |
| ?? | SHA256 | `src/Revestik.Public/wwwroot/css/public-cart-corporate.css` | `6F0A66423CE80EFAEB2E83569A88453BE785FFEF593DED1A310C0A02D701427F` |
| ?? | SHA256 | `src/Revestik.Public/wwwroot/css/public-contact.css` | `2018EE4A7672E4253BF443B2CD7064DCB10446610AD15F25379B0055C09A4CC8` |
| M | SHA256 | `src/Revestik.Public/wwwroot/css/public-projects.css` | `D2EEDA57EE0181E7EFC4A0FB3E64022258378004D4D8947351EB2541B4FBE1C1` |
| M | SHA256 | `src/Revestik.Public/wwwroot/css/public.css` | `58CE29AEB0E7A02A838FA4123AAE3A481DCA393C484C85F2212A12ACD8D5EAF5` |
| M | SHA256 | `src/Revestik.Public/wwwroot/js/public-catalog-search.js` | `4C82891018DE18D51C131EA92A25D67BC656090C2908A63FAF84B1B155436062` |
| M | SHA256 | `src/Revestik.Public/wwwroot/js/public-featured-products.js` | `2BA8469160817B67CC45296942340C4B0F486BEBA94AD63BC99B6F2FE5A207C8` |
| M | SHA256 | `src/Revestik.Public/wwwroot/js/public-hero.js` | `2DA36887BBCCE8A54F598AA2CD8D036C6B823207E9E414E31CAD1DA2B07CE7E4` |
| M | SHA256 | `src/Revestik.Public/wwwroot/js/public-image-viewer.js` | `A3CED57589D9E0713FF0F785C001EF632F5AB726CE536AB6C38AD2667A19E9BF` |
| M | SHA256 | `src/Revestik.Public/wwwroot/js/public-inline-editor.js` | `BBFBE27B251501AF97E9B6F2169E248EC72CC84F981F7D80549BA11449712892` |
| M | SHA256 | `src/Revestik.Public/wwwroot/js/public-nav.js` | `09D919B189C80C66AF6D4C063F54652BAF66538CC27C9B69FF106FF612D578A5` |
| ?? | SHA256 | `src/Revestik.Public/wwwroot/js/public-product-quantity.js` | `CF31CA8526BF5B762D4E5D0DE9A5C605C47C11C113450A6E4CDA4B575F6A61A0` |
| ?? | SHA256 | `src/Revestik.Public/wwwroot/js/public-project-showcase.js` | `5217AD9A072950AAAE739BA80CEC7EDA62B5EB3DFF8365D46B9CDEA8ED60D1C1` |
| M | SHA256 | `src/Revestik.Shared/PublicSite/SolutionsSectionDefaults.cs` | `FEB6DCFDD91E126FF8F6C31E5A85CA807EB7C0B616EC91CA23037E68E8C2A945` |
| M | SHA256 | `tests/Revestik.Api.Tests/PublicCatalog/PublicSolutionsSectionContractTests.cs` | `D4F86CA3BF4E2F815CA9B34C8A525CF6D491F4C2DB1C8672BC2A833149601391` |
| M | SHA256 | `tests/Revestik.Api.Tests/PublicCatalog/PublicSolutionsSectionEndpointSqlTests.cs` | `0B2DE5CC91263371AC42876E892CF27111D02C4613A5EB57D6A3309989FF1EEE` |

### Documentation paths — after 10E installation

| Status | Method | Path | Expected hash |
| --- | --- | --- | --- |
| M | SHA256 | `AGENTS.md` | `2C07C7F32B3FD1E9E55E5A7C9C533B213B4565751F89AA2F979D10778E437B59` |
| M | SHA256 | `docs/ARCHITECTURE.md` | `90237814FBD5DDAEE5A953EF614FB1F63526C30646C6A80FE8185EE7F8DDE761` |
| M | SHA256 | `docs/BUSINESS_RULES.md` | `D5022257CD3A46D3928AC2A96CA7D292B2200CFAF19084590F8CA57CC4A15B0F` |
| ?? | SHA256 | `docs/DESIGN.md` | `FDD6416EB2232856BAA969F5D2503EFE7BB22A79CE59B33C7F4ED9AC593D9BB8` |
| M | SHA256 | `docs/DEVELOPMENT.md` | `E38C61E960BE3D1628173ABEF9FDCDC145B5A09C15DFAD18F34E5EA16E2A045A` |
| ?? | SHA256 | `docs/FINAL-UX-01-HOME-PLAN.md` | `2578E24CD56C519F7D01BD6EE0B96A1C7409BF3E85E08B931F3568722EF40A14` |
| M | SHA256 | `docs/OPERATIONS.md` | `5C983D3B3727219C38204336EFC168C9B763BE67512732D5105F6253506A9002` |
| M | SHA256 | `docs/PUBLIC-WEB-01-MASTER-CHECKPOINT.md` | `BFCD179E28301CFD19E7DE5A0756BDC95FA6147E45CD7E235C7D3CA0FCF7B2CC` |
| M | SHA256 | `docs/REVESTIK-FINAL-CLOSURE-PLAN.md` | `B8BABF587112762A7D4321E98671FF7031E254BC93F0AE2D1E4E527890402011` |
| M | SHA256 | `docs/REVESTIK-OPTIMIZATION-MASTER-PLAN.md` | `A9D19C05168549F1E889DDA3D5DE7EF0F6D8F13E483BA2900477D40AC0D64FFC` |
| M | SHA256 | `docs/ROADMAP.md` | `FB0E4D2FC9EFA15E473A73C0617498381EC0E8BBA5EBE1C1B4FAACF97C32C0AB` |
| M | SHA256 | `docs/SECURITY.md` | `665E9ED030935A7630B344E3C9E76F1DE6155DC526B911E2B1D75BA6D49228EA` |
| ?? | Package | `docs/FINAL-UX-10-RELEASE-READINESS.md` | Covered by externally verified package SHA-256 and entry hash; no recursive self-hash. |

### Documentation preflight — before 10E installation

These existing files must match the exact bytes received in the 10E input ZIP. Do not overwrite unrelated edits. The new release record must not exist before initial installation.

| Method | Path | Expected previous hash |
| --- | --- | --- |
| SHA256 | `AGENTS.md` | `C4C2558870F0A4FF7F3822549595298E0E7CCD0D23DCEDD1552D622DFC98AA3D` |
| SHA256 | `docs/ARCHITECTURE.md` | `540154AC0A44A023BBFA2E154E75921D187D6B147A60037F09141A7D20873850` |
| SHA256 | `docs/BUSINESS_RULES.md` | `EDCA209476565A772EC937427040476D179C9D98E7ECD048DB4C0E6DFB9D2754` |
| SHA256 | `docs/DESIGN.md` | `FA184A4DA74CE09173863F73A5DF7D03403A64A48F19029A56E77D73622F4C82` |
| SHA256 | `docs/DEVELOPMENT.md` | `D1BCDBD746DABAFCE3CE630BA28A829460294E8C7C723A3876B2972AB3C9A65A` |
| SHA256 | `docs/FINAL-UX-01-HOME-PLAN.md` | `D8EA353142F0B5259ECD589F028BBAA5BDB46AE92E17476C083A3FBEDB21820B` |
| SHA256 | `docs/OPERATIONS.md` | `2B8FF0AF37FB9A16E78E616D38F5D65E841BF5DDC4E6E4B54481AD72BA8D00D4` |
| SHA256 | `docs/PUBLIC-WEB-01-MASTER-CHECKPOINT.md` | `F34A71FE395657D794D34486CEC250EFFF1B6D26F7F322CF1D03E67A7901416A` |
| SHA256 | `docs/REVESTIK-FINAL-CLOSURE-PLAN.md` | `09BA06C92D8E00FEF1FDAF7E985A680FEE862C25A88D92678533FEE603773C21` |
| SHA256 | `docs/REVESTIK-OPTIMIZATION-MASTER-PLAN.md` | `83A2107CC2B58B418FB40EC45B9366393C5A727145CC8D9C3E65BC27F32D4B67` |
| SHA256 | `docs/ROADMAP.md` | `E62CDB1118D6FC32D5CF30204EB6BD786ACE138E6126AA3A12BED9BCE30D85FE` |
| SHA256 | `docs/SECURITY.md` | `52E3819C71F2814BA192945CDEABEA13BF9FCE59FA3F58FE4F62B6E849BD1789` |

### Preserved commercial assets — not changed paths

| Method | Path | Expected hash |
| --- | --- | --- |
| GitBlob | `src/Revestik.Public/wwwroot/js/public-cart.js` | `fa264d0da5649970db06702f01f37b1b15cfd76d` |
| GitBlob | `src/Revestik.Public/wwwroot/css/public-cart.css` | `409159cd69c220bde0ec661ae74c5c14ce0e529a` |
| GitBlob | `src/Revestik.Public/wwwroot/js/public-auth.js` | `660cc5c21d8577dc49f1b59d4caa833755b46097` |
| GitBlob | `src/Revestik.Public/wwwroot/css/public-auth.css` | `083c9694477538cc8a0c7e4a8b36bcc3a918dfb1` |

## 7. Documentation audit and acceptance

10E updates AGENTS, roadmap, closure plan, architecture, development, operations, security, design and historical Home plan; annotates the business rules, public master checkpoint and optimization master plan with current status; and adds this record. All normative business-rule identifiers and text are preserved, and ADRs and the historical Azure checkpoint are retained byte-for-byte outside the delivery. No normative behavior or architecture decision was changed. Operations corrects the obsolete root-401 expectation and SQL-independent liveness description, and dates the historical production capacity. Development documents the explicit local shared-memory SQL connection and public login override. Security records the local cart key correction and acceptance limits. Historical plans and older checkpoints remain provenance; their older status statements do not override this record. Links to the current release record use repository-relative paths.

Acceptance: verify the documentation-only ZIP, baseline and expected paths, all functional hashes, final document hashes, unchanged preserved assets, unstaged scope and Markdown diff. No additional build or regression is required solely for this update. Stop after local verification; Git synchronization, production audit, schema, rollout and launch each require independent approval.
