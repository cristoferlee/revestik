# REVESTIK — FINAL-UX-01 · Home implementation plan

**Date:** 2026-11-30  
**Status:** HISTORICAL PLAN — Home phases accepted locally; superseded for execution by FINAL-UX-10 release record.
**Repository location:** `docs/FINAL-UX-01-HOME-PLAN.md`
**Design authority:** `docs/DESIGN.md` (companion draft)  
**Read-only evidence baseline:** `9d4757d1d2a5ecca40b12109ff3582ef8a2eb64b`

## Closure update — 2026-12-08

P1–P8 and the approved corrective refinements were completed and accepted as part of the public redesign. The design was subsequently extended to Finishes, product details, Projects, case studies, Solutions, About, Contact, cart and the development registration preview. FINAL-UX-10A verified the accumulated 37 paths; 10B–10D established local functional, performance and full regression evidence. The [FINAL-UX-10 release record](FINAL-UX-10-RELEASE-READINESS.md) supersedes the execution gates and open investigation items below for the completed local scope. The original plan is preserved as historical rationale, not an instruction to repeat implementation or tests. Separate production, Git, legal, SEO and authentication approvals remain mandatory.

## Historical pilot plan (2026-11-30)

## 1. Objective and authorization boundary

Implement the approved Home pilot in the existing `Revestik.Public` Razor SSR application, integrated into `Revestik.Api`. Owner accepts visual direction, not code changes, repository writes, database operations or deployment. Follow `AGENTS.md`: **INVESTIGATE → PLAN → APPROVE → IMPLEMENT → VERIFY → STOP**. Each bounded phase must have explicit approval, a scoped verification result and a stop before the next phase. Approving the plan is not approval to commit, push, deploy, migrate, change indexing or delete files.

Home is `/es`, `/en`, `/de`; shared layout changes necessarily affect adjacent public pages, but redesign of their content and administrative UI is out of scope. Keep SEO, authentication, roles, CSRF, publication, localized URLs, cart, public/private boundaries, persistence and business rules unchanged. Do not modify SQL, image storage/cleanup or investigate existing image 404 causes (owner transferred these to the SQL workstream). A localized visual fallback is in scope. Do not enable legal routes in production. No React, Tailwind, packages, new font downloads, external services, campaign/LLM/theme engine or infrastructure changes.

## 2. Evidence and unresolved investigation

Confirmed by owner PowerShell output: HEAD and `origin/main` both at the baseline, zero pending files at that time. GitHub comparison to `8645944a2ce5ec58cda12d4e5a29dbbdab187c9e`: one commit, 132 changed files, 100 under tests, 26 under public project, 5 API, 1 Client; no public CSS changes in that comparison. Owner previously reported 1714/1714 tests, 0 failed/skipped, 916.4 s; historical, not rerun or independently verified here. Remote main and local state may have advanced since the report: revalidate before writing.

Reviewed current pinned files: `AGENTS.md`, `App.razor`, `PublicLayout.razor`, `PublicAccountControls.razor`, `Home.razor`, `ProjectGallery.razor`, `PublicZoomAction.razor`, `PublicInlineEditor.razor`, `PublicProjectsReader.cs`, `public.css`, `public-nav.js`, `public-hero.js`, `public-featured-products.js`, `public-cart.js`, `public-image-viewer.js`, selected hosting/SEO/cache tests. Prior desktop screenshots inspected. Not all editor JS modules, test fixtures or CSS interactions have been traced in full; inventory before implementation.

| Evidence gap | Required before affected implementation |
|---|---|
| Exact local HEAD, branch, clean tree, current CI | Read-only Git status/log and owner-approved baseline; reconcile changes rather than overwriting them. |
| Actual mobile, menu, three-language and editor renders | Capture local baseline at 390 px and desktop, at least ES/EN/DE; inspect real layout and open editor. |
| Transparent-header logo | Locate authorized light variant or approve unchanged-logo contrast treatment; no synthetic logo. |
| Editor DOM dependencies | Trace JS imports/modules and selectors from actual source (do not guess filenames); map `data-editor-project-id`, Home section targets, hero slots, open/close and save behavior. |
| Carousel and viewer contracts | Trace how hidden project elements interact with viewer grouping and focus; preserve actual item ordering and API limit. |
| Media dimensions/quality | Inspect intrinsic dimensions of available local media; existing 404 root cause excluded; use controlled missing-media fixtures for fallback. |
| Locale content | Owner supplied mixed-language screenshot; determine if saved translations/fallback account for it. Preserve existing Spanish fallback and do not edit translation records without approval. |
| Baseline performance | Same Release build, local environment, browser, viewport/network/CPU/cache settings and test dataset before/after; no production SQL probe. |
| Test infrastructure | Inspect current test project configuration, existing fake HTTP handlers and fixture dependencies before selecting filters. Confirm two-worker invocation for installed runner. |

Do not mark INVESTIGATE complete until required phase-specific evidence is gathered. A documentation draft can precede that evidence; no blind implementation.

## 3. Architectural dependency map

Root `src/Revestik.Public/` below, unless noted.

| Existing area | Confirmed dependency and protection |
|---|---|
| `Components/App.razor` | SSR head metadata, canonical/hreflang rules, existing CSS/JS, conditional privileged editor islands and global photo dialog. Public visitors must not acquire editor scripts/circuit. |
| `Components/Layout/PublicLayout.razor` | Header, primary nav, locale links, account and cart, WhatsApp, footer. Shared by public routes. Development-only legal links are deliberate gate. |
| `Components/Layout/PublicAccountControls.razor` | Feature gates, actual public login/registration state, employee administration, login return path, logout and feedback. Preserve logic. |
| `Components/Pages/Home.razor` | Hero, featured projects/products, solutions, advantages, contact; existing three Catalog reads (hero, sections, featured products) with separate error handling. Preserve content and metadata. |
| `Components/Pages/ProjectGallery.razor` | Shared Home/Projects rendering; `IsFeatured` selects reader, list pagination and status metadata. Preserve non-Home markup/semantics, published-only data and detail hrefs. |
| `Services/PublicProjectsReader.cs` | Existing one featured HTTP request per rendering path, no administrator cookies; preview DTO lacks intrinsic cover dimensions. Keep unchanged. |
| `Components/Pages/PublicZoomAction.razor` and `wwwroot/js/public-image-viewer.js` | Separate photo button, gallery by `data-gallery`, dialog, close/keyboard/focus return. Do not duplicate viewer. |
| `Components/Editor/PublicInlineEditor.razor` | Existing authorized Home slots, section edits and persistence. Trace JS attachment selectors before changing markup. |
| `wwwroot/js/public-nav.js` | Current menu toggle, click-outside and Escape; currently Escape unconditionally focuses menu after close, so revised handlers must scope closure and focus. |
| `wwwroot/js/public-hero.js` | Existing 6000 ms auto-rotation, pause, reduced motion, visibility, hover/focus. Preserve timer lifecycle and text/image synchronization. |
| `wwwroot/js/public-featured-products.js` | Manual independent gallery, deferred source assignment (`data-featured-src`), first image/link without JS. |
| `wwwroot/js/public-cart.js` | Existing delegated add action, disabled state, localized status/notice, count, guest local storage or server cart, CSRF, initialization. Extend presentation only if needed; no second write. |
| `wwwroot/css/public.css` | Existing shared tokens and layout rules. Currently three project columns, five product columns, shared header and editorial rules; scope new Home styling. |
| `wwwroot/css/public-auth.css`, `public-cart.css`, `public-projects.css`, `catalog.css` | Overlapping styles on shared UI; inspect cascade and change only directly affected shared rules if approved. Editor CSS remains protected. |

Sources are pinned to the checkpoint. No API/controller, reader, DTO, EF migration or admin UI change is planned. If evidence reveals a necessary contract/behavior change, STOP and request separate scope approval.

## 4. Phased implementation proposal

All paths are candidates pending per-phase approval and local trace, not a guaranteed diff. Prefer targeted changes to existing files. A Home-specific stylesheet or JS file is permitted only if investigation shows that it provides a clearer bounded scope; proposed names are not existing files. Update existing asset version/cache-busting consistently only for changed assets. No duplicated global CSS system.

### P0 — Baseline and contract freeze (INVESTIGATE only)

Capture current commit, source selector inventory, active local launch configuration, actual CSS cascade, SSR HTML and network request counts, screen captures, and focused test selection. Start local API alone using documented HTTPS launch profile after checking local test/dev database configuration. No production DB access. Record owner-approved copy/media or preserve current values. Do not change repository. Deliver source-to-selector map, baseline screenshots and reproducible performance protocol. STOP for P1 approval.

### P1 — Token foundation (FINAL-UX-01B)

**Candidate files:** `wwwroot/css/public.css`; `Components/App.razor` only if a scoped stylesheet is justified. Introduce approved semantic aliases using existing variables (`--brand-gold`, `--gold-text`, `--footer-bg`, `--text`, `--muted`, `--surface`, `--max`, etc.) as appropriate. Scope new spacing/typography defaults to Home and planned shared surfaces; preserve legacy non-Home computed styles. Define button/link/focus/radius/motion roles without new visual abstractions. Do not extract unused tokens or apply global resets. Verify style paths, actual contrast, no adjacent-route visual regression. STOP.

### P2 — Header, language and mobile navigation (HOME-01)

**Candidate files:** `Components/Layout/PublicLayout.razor`, `wwwroot/css/public.css`, `wwwroot/js/public-nav.js`; `public-auth.css`/`public-cart.css` only for narrow existing header conflicts. `PublicAccountControls.razor` normally unchanged. Use existing server-side page identity to limit transparency to Home. Keep non-Home header readable. Define initial and compact state without shifting document layout; use minimal scroll-state logic (threshold/sentinel after inspection), avoid per-frame layout read/writes. Maintain authorized logo, cart count and auth actions. Place locale links in accessible disclosure with no-JS fallback. Ensure mobile menu supports appropriate closure and focus restoration, long emails, DE text, editor dialogs. No duplicate menus/IDs or login/cart requests. Verify public customer/admin/guest states and non-Home routes. STOP.

### P3 — Hero (HOME-02)

**Candidate files:** `Components/Pages/Home.razor`, `wwwroot/css/public.css`, `wwwroot/js/public-hero.js` only if necessary. Keep all existing `data-hero-*` hooks, H1, saved slot content, versioned sources, three slides, localized controls and CTA routes. Update layout, scrim, responsive heights, progress and controls. Preserve 6 s timer behavior, pause, visibility, focus, reduced motion and SSR first slide. Check every photo for overlay contrast, native size and crop. Current code assigns `src` to all three slides with first high and later auto fetch priority; do not claim later slides are already deferred. Assess current load before proposing any change to image scheduling; preserve accessibility, rapid manual next and editor state. STOP.

### P4 — Projects (HOME-03)

**Candidate files:** `Components/Pages/ProjectGallery.razor`, `Components/Pages/Home.razor` only if required, `wwwroot/css/public.css`; minimal scoped progressive JS if justified, registered in `App.razor` as needed. Branch only on existing featured mode. Manual desktop Showcase, one visible feature, count-aware controls, localized commercial empty state, distinct failure state; mobile vertical presentation of available featured items. Preserve original SSR links, content, `data-editor-project-id`, keys, alt text, existing one featured request, viewer trigger and gallery. No calls to project details for preview dimensions, no new DB or DTO fields. Existing non-featured pagination/status/SEO path unchanged. Keep all item links accessible without JS; hide only enhanced inactive content and prevent hidden focus; ensure responsive transitions reset visibility and viewer grouping safely. Verify 0/1/2/3 and any larger actual returned count, load failure, viewport resize, keyboard, viewer return focus, no duplicate fetches. STOP.

### P5 — Products (HOME-04)

**Candidate files:** `Components/Pages/Home.razor`, `wwwroot/css/public.css`, `wwwroot/css/public-cart.css` only where quick-add is directly affected; `public-featured-products.js`/`public-cart.js` only if evidence requires a minimal presentation hook. Keep selectors `data-featured-gallery`, `data-featured-slide`, `data-featured-src`, prev/next/status, and `data-public-cart-add`, `data-public-cart-activate`, `data-product-id`, `data-product-slug`. Preserve existing lazy first image and deferred later sources; align actions with flexible layout, not fixed title clipping. Use contain as conservative default for packshots, safe cropping only where existing data supports it; preserve native size. Handle missing/404 with one neutral fallback and no retry loop, without SQL diagnosis or data edits. Keep existing localized notice and cart count as confirmed result; do not invent per-button success before existing action resolves, no duplicated click handler/mutation. If card-specific feedback requires a hook, approve it narrowly after reading actual async flow. Verify 0–5 products, 1–5 photos, long ES/EN/DE text, guest/customer/forbidden, success/failure/pending and rapid click. STOP.

### P6 — Solutions and Advantages (HOME-05/06)

**Candidate files:** `Components/Pages/Home.razor`, `wwwroot/css/public.css`. Warm editorial split, existing media and text; four editable advantages, decorative SVG icons, optional subtle entry motion. Retain `SectionValue`, `AdvantageCards`, existing Home section keys, fallback logic, photo viewer data attributes and source version. No editor DTO or saved content changes. Icons represent slots, not new factual claims. Optional reveal must leave SSR visible if JS fails/reduced motion; reuse any existing mechanism instead of new framework. Verify editor save/refresh/exit and mobile/translation layout. STOP.

### P7 — Contact and Footer (HOME-07)

**Candidate files:** `Components/Pages/Home.razor`, `Components/Layout/PublicLayout.razor`, `wwwroot/css/public.css`. Navy CTA, existing WhatsApp helper, optional secondary existing Contact route after approval. Footer A with authorized brand, existing full data, three columns, back-to-top anchor and subtle link feedback. Preserve `HostEnvironment.IsDevelopment()` legal gating, current copyright, email/tel/WhatsApp links, routes and localization. No legal activation. If adding language links to footer, reuse existing routing. Verify no anchor overlap with sticky header and no scroll animation under reduced motion; all public pages smoke-tested for shared layout. STOP.

### P8 — Integrated Home QA and owner acceptance (HOME-08/09)

No new broad redesign. Resolve only verified failures in separately approved small diffs. Verify all Home states, SSR/SEO, adjacent routes, editor and accessibility/performance acceptance below. Review exact Git diff and no unintended files. The owner accepts real before/after captures and interaction results, not chat mockups. Only then propose extraction/reuse of proven patterns and final DESIGN.md update. Do not expand to Finishes or other pages, commit/push/deploy or enable indexing.

## 5. Verification strategy — .NET test guard

Use INVESTIGATE → PLAN → APPROVE → IMPLEMENT → VERIFY → STOP. Inspect existing tests and fixtures first. Lightest correct infrastructure: CSS/browser checks for appearance, pure unit tests for pure rules, existing stub HTTP host for SSR/SEO if it proves contract, actual SQL only when affected persistence/security/cache invariants genuinely require it. No new SQL fixture, redundant host, artificial delay, duplicate coverage or weakened assertion for speed. Preserve existing isolation/disposal. Use focused filters first and at most two workers where supported/appropriate; confirm current runner and fixture setup. Full regression requires explicit approval. Do not report historical test counts as current results.

| Priority | Scenario / suite candidate | Scope and evidence |
|---|---|---|
| Must | Real local browser screenshots, interaction and keyboard flows | All visually changed sections, ES/EN/DE, guest/editor; CSS-only changes do not justify SQL tests. |
| Must when markup/shared layout changes | `PublicSiteHostingTests`, `PublicSiteStaticAssetsTests` | Existing SSR and static-asset paths; inspect production fixture dependency, select only needed methods/classes. |
| Must when editor hooks/layout/assets change | `PublicInlineEditorAccessTests` | Current class has tests for opted-in admin, ordinary SSR, unauthorized access, cookie isolation; existing development/fake catalog factory. Manual actual editor interaction still required. |
| Must when Home head/links/markup change | `PublicSeoMetadataTests`, `PublicSeoLanguageTests`, `PublicSeoDynamicHostingTests`, `PublicSeoPolicyTests`, `PublicSeoStructuredDataTests`, `PublicSeoUrlTests`, `PublicSeoDiscoveryTests` | Select relevant Home/shared-layout cases after reading fixtures; preserve canonical/hreflang/robots/OG/structured data; no sitemap SQL solely for styling. |
| Targeted when alt/image markup changes | `PublicImageTextTests` | Pure localized alt/name behavior; browser for actual fallback and sizing. |
| Targeted when account/cart controls affected | `PublicCartRouteTests`, `PublicAuthenticationReturnPathTests`, `PublicSessionClassificationTests`, `PublicGoogleLoginBoundaryTests` and `PublicCartEndpointAuthorizationTests` as needed | Preserve links, classification, authorization, CSRF and actual cart feedback. Real SQL cart integration only if mutation path changes and approved. |
| Targeted only when related behavior changes | `PublicHomeHeroAuthorizationTests`, `PublicHomeSectionAuthorizationTests`, `PublicProjectAdminSecurityTests` | Relevant editor/authorization boundary, not a blanket run. |
| SQL gate only if affected and approved | `PublicHomeOutputCacheTests` | Confirmed real `SqlServerIntegrationTestFixture`, cache invalidation after admin save; no need for CSS-only changes. Preserve coverage. |
| Smoke | Acabados, product/category, Proyectos/list/detail, Soluciones, Nosotros, Contacto, Carrito, development legal routes, administration entry | Existing localized links, HTTP status, nav/footer/auth/cart/viewer/editor boundaries. No content redesign. |
| Out of scope | Sales, inventory, accounting, purchase, Hacienda, PDF internals, migrations, SQL media remediation | Unchanged business logic. Full suite only at separately approved gate. |

Candidate command shape after approval, not executed: build `Revestik.sln` Release if relevant; run `dotnet test tests/Revestik.Api.Tests/Revestik.Api.Tests.csproj --configuration Release --no-build --no-restore --filter '<verified FullyQualifiedName filter>' --logger 'trx;LogFileName=home-focused.trx'` with validated xUnit worker configuration (the placeholder is intentional, not a ready run). Use --no-build/--no-restore only with a matching successful build and restored dependencies. Record wall-clock duration, test counts/pass/fail/skip, fixture/SQL starts where observable, and testhost/process-tree peak memory using consistent measurement. If memory or container starts are not measurable, label unknown. Do not launch repeated regressions to generate statistics. Investigate meaningful time/memory regressions before adding tests.

## 6. Browser acceptance matrix

Proposed viewport matrix: 320/375/390/430/768/1024/1280/1440/1920/2560 CSS px. Sweep all widths for overflow and layout; deep functional checks at 390 and 1440 in ES/EN/DE, with narrow/longest text and editor at additional sizes. Chromium/Edge primary on owner's Windows machine; Firefox and Safari/WebKit when actual access exists. Do not assert unavailable browser coverage. Test zoom 200%, 320 CSS px reflow, keyboard-only, reduced motion, no-JS SSR paths and one touch device if available.

| Flow | Acceptance |
|---|---|
| Home first load | Localized SSR content, correct H1 and metadata; no new public interactive-server dependency; correct header contrast, no blocked CTA. |
| Header | Transparent only on Home top; compact white at scroll; stable layout, all visible actions; dropdown/menu Escape and focus; click outside; no overlap with editor/dialog. |
| Hero | 3 slides, correct title/description association, pause/prev/next, current indication; reduced-motion, hover/focus and hidden document behavior. |
| Project showcase | 0/1/multiple, failure, real links, keyboard, responsive desktop/manual to mobile/vertical, no repeated requests, viewer open/close/focus and editor association. |
| Products | 0–5, missing image fallback, photo navigation, long titles and aligned actions; correct per-item links, cart confirmed feedback, errors and pending. |
| Solutions / Advantages | Correct persisted content, editor anchors, viewer, four advantages and no animation barrier. |
| Contact / Footer | Real configured WhatsApp action, contact info complete, back-to-top accessible, legal gating unchanged, no navigation dead ends. |
| Auth / editor | Guest cannot receive editor assets or privileges, ordinary customer cannot edit; opted-in administrator can edit, save and exit; admin navigation and CSRF unchanged. |
| Accessibility | Target WCAG 2.2 AA; manual semantics/focus/keyboard/contrast/labels/announcements/reflow/motion; no claim of conformance from a partial scan. |

For known 404s use stable screenshots and test a controlled missing image. Do not alter records, retry them indefinitely or treat placeholder rendering as SQL remediation. If unavailable assets prevent visual approval, record dependency and use an authorized local fixture; acceptance of the actual image composition remains pending.

## 7. Performance and cost guardrails

Baseline before change and compare equivalent Release build and fixture data, same browser/viewport/CPU/network/cache. Separate cold/warm runs; proposed three comparable lab runs per selected scenario, use median and retain individual data. Record actual network count, CSS/JS transfer size, image requests/bytes, document TTFB, LCP, CLS, scripting/long tasks, relevant interaction latency, and SQL/HTTP calls only from existing authorized local instrumentation. No extra telemetry service. Proposed review budgets: LCP <=2.5 s, CLS <=0.1 in controlled tests; field INP <=200 ms only with adequate real field evidence, lab interaction traces as diagnostic not field INP. These are planning targets, not current measurements or guaranteed field scores. Investigate meaningful regressions (proposed trigger >10% median LCP regression or unexplained new requests/bytes); reconcile noise and dataset before blocking. No new Home catalog/project reader calls, no duplicated cart mutation, no eager loading all product gallery images, no new font/library requests, no new authenticated/editor runtime for anonymous visitors. No new DB wakeup mechanism or Azure deployment. The existing Home reads may already involve SQL; do not claim zero SQL or exact Azure savings without evidence. No speculative production polling.

## 8. Approval, rollback and delivery

1. Approve this draft as the technical direction and P0 read-only evidence collection. Design approvals do not authorize code.
2. Close P0 with updated checkpoint, selectors/fixtures, actual mobile/editor evidence, logo decision and baseline measurements (or explicit exceptions). Confirm final P1 file allowlist, acceptance criteria and owner authorization.
3. For each phase, use a clean approved working baseline or isolated branch if owner authorizes it. Preserve unrelated work. Provide complete repository-relative changed files only if requested, no unsolicited installers/archives. Review Git diff, test evidence and screenshots, record open issues, STOP.
4. If failed, keep changes isolated; use targeted revert/restore only with owner authorization and exact diff, never destructive reset or deletion. No migration is planned; no DB rollback. A scope expansion requires fresh approval.
5. Integrated owner visual approval plus technical acceptance precedes component reuse. Separate approval for full regression, final documentation write, commit/push, deployment, production smoke checks and formal launch/indexing.

**Deliverables for VERIFY:** file-level diff, before/after screenshots, responsive/language/state matrix, actual focused test/TRX summary with counts/timing/memory evidence, network/performance comparison, editor/auth/SEO smoke results, and remaining risks. Use `AGENTS.md` status vocabulary; do not mark COMPLETED without implementation and verification.

## 9. Sources

All GitHub references pinned to the owner-reported baseline:

- [AGENTS.md](https://github.com/cristoferlee/revestik/blob/9d4757d1d2a5ecca40b12109ff3582ef8a2eb64b/AGENTS.md)
- [App.razor](https://github.com/cristoferlee/revestik/blob/9d4757d1d2a5ecca40b12109ff3582ef8a2eb64b/src/Revestik.Public/Components/App.razor), [PublicLayout](https://github.com/cristoferlee/revestik/blob/9d4757d1d2a5ecca40b12109ff3582ef8a2eb64b/src/Revestik.Public/Components/Layout/PublicLayout.razor), [PublicAccountControls](https://github.com/cristoferlee/revestik/blob/9d4757d1d2a5ecca40b12109ff3582ef8a2eb64b/src/Revestik.Public/Components/Layout/PublicAccountControls.razor)
- [Home](https://github.com/cristoferlee/revestik/blob/9d4757d1d2a5ecca40b12109ff3582ef8a2eb64b/src/Revestik.Public/Components/Pages/Home.razor), [ProjectGallery](https://github.com/cristoferlee/revestik/blob/9d4757d1d2a5ecca40b12109ff3582ef8a2eb64b/src/Revestik.Public/Components/Pages/ProjectGallery.razor), [PublicProjectsReader](https://github.com/cristoferlee/revestik/blob/9d4757d1d2a5ecca40b12109ff3582ef8a2eb64b/src/Revestik.Public/Services/PublicProjectsReader.cs), [PublicInlineEditor](https://github.com/cristoferlee/revestik/blob/9d4757d1d2a5ecca40b12109ff3582ef8a2eb64b/src/Revestik.Public/Components/Editor/PublicInlineEditor.razor)
- [public.css](https://github.com/cristoferlee/revestik/blob/9d4757d1d2a5ecca40b12109ff3582ef8a2eb64b/src/Revestik.Public/wwwroot/css/public.css), [public-nav.js](https://github.com/cristoferlee/revestik/blob/9d4757d1d2a5ecca40b12109ff3582ef8a2eb64b/src/Revestik.Public/wwwroot/js/public-nav.js), [public-hero.js](https://github.com/cristoferlee/revestik/blob/9d4757d1d2a5ecca40b12109ff3582ef8a2eb64b/src/Revestik.Public/wwwroot/js/public-hero.js), [public-featured-products.js](https://github.com/cristoferlee/revestik/blob/9d4757d1d2a5ecca40b12109ff3582ef8a2eb64b/src/Revestik.Public/wwwroot/js/public-featured-products.js), [public-cart.js](https://github.com/cristoferlee/revestik/blob/9d4757d1d2a5ecca40b12109ff3582ef8a2eb64b/src/Revestik.Public/wwwroot/js/public-cart.js), [public-image-viewer.js](https://github.com/cristoferlee/revestik/blob/9d4757d1d2a5ecca40b12109ff3582ef8a2eb64b/src/Revestik.Public/wwwroot/js/public-image-viewer.js)
- [PublicSiteHostingTests](https://github.com/cristoferlee/revestik/blob/9d4757d1d2a5ecca40b12109ff3582ef8a2eb64b/tests/Revestik.Api.Tests/Hosting/PublicSiteHostingTests.cs), [PublicInlineEditorAccessTests](https://github.com/cristoferlee/revestik/blob/9d4757d1d2a5ecca40b12109ff3582ef8a2eb64b/tests/Revestik.Api.Tests/Hosting/PublicInlineEditorAccessTests.cs), [PublicImageTextTests](https://github.com/cristoferlee/revestik/blob/9d4757d1d2a5ecca40b12109ff3582ef8a2eb64b/tests/Revestik.Api.Tests/Hosting/PublicImageTextTests.cs), [PublicSeoDynamicHostingTests](https://github.com/cristoferlee/revestik/blob/9d4757d1d2a5ecca40b12109ff3582ef8a2eb64b/tests/Revestik.Api.Tests/Hosting/PublicSeoDynamicHostingTests.cs), [PublicHomeOutputCacheTests](https://github.com/cristoferlee/revestik/blob/9d4757d1d2a5ecca40b12109ff3582ef8a2eb64b/tests/Revestik.Api.Tests/PublicCatalog/PublicHomeOutputCacheTests.cs)
- Owner's local test/file inventory and approvals; plugin methods: Awesome DESIGN.md, Website Design, Taste and Web App QA Release Copilot (regression, responsive, performance, accessibility).

**Original pilot-plan result (2026-11-30):** documentation prepared only. No source modification, build, test run, browser execution, SQL request, Git write, commit, push, deployment or indexing action performed as part of this plan.
