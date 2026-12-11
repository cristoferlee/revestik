# Security model

> Security design baseline: 2026-11-10; local acceptance update: 2026-12-10. This describes the repository-visible security design and the production behavior reported by the project owner. It is not an independent audit of the live Azure environment.

## Security boundary

`Revestik.Api` is the trusted ASP.NET Core host for the modular monolith. The solution contains four application projects: `Revestik.Api`, `Revestik.Client`, `Revestik.Public`, and `Revestik.Shared`; automated checks live in `Revestik.Api.Tests`.

- `Revestik.Client` is the administrative Blazor WebAssembly application. Its code runs in an untrusted browser. Hiding controls or routes is not authorization.
- `Revestik.Public` supplies public-facing Razor Components / server-side rendering (SSR) and restricted interactive editing components. Public rendering must not expose private business data.
- `Revestik.Shared` contains contracts, not an alternate security or persistence boundary.
- The API enforces authorization, domain rules, project scope, financial constraints, file access, and relevant antiforgery checks. Database constraints and transactions reinforce critical invariants.

The common application host serves the administrative UI below `/administracion` and the public site at its public routes. Sharing an origin does **not** imply sharing permissions: administrative endpoints remain protected, and public read endpoints must return only explicitly permitted data.

## Authentication and authorization

- ASP.NET Core Identity manages application users and application sessions, with Google OAuth as the external sign-in provider. A successful Google identity check does not automatically authorize administrative functions.
- Administrative operations use server-enforced roles, policies, and resource-level checks. In particular, public catalog management endpoints under `/api/admin/public-catalog` require the Administrator policy.
- The administrative entry point is `https://revestikcr.com/administracion`; unauthenticated users encounter the Google sign-in flow as appropriate. Authentication callbacks, return URLs, forwarded scheme/host, and cookie behavior must be verified after domain or route changes.
- Sensitive administrative changes and selected security events are recorded in audit entries. Application cookies, not browser-stored bearer tokens, establish the normal authenticated session.
- Cookie-authenticated state-changing endpoints must enforce their configured antiforgery protection. Public catalog mutations use an antiforgery endpoint filter, including staged-media operations; client validation alone is insufficient.

## Public site, publishing, and visual editor

The public product catalog is independent of internal inventory records, even though categories, subcategories, and units of measure are shared. Internal stock, customer, project, payment, Gmail, and fiscal data must not be exposed through public endpoints.

- Public product reads use publication and visibility checks. A product must be published, not archived, and associated with a publicly visible classification. Public product detail and image endpoints additionally verify visibility; unpublished or unavailable resources must not be disclosed by their identifiers.
- The new same-origin inline editor is rendered only on recognized public routes when `PublicEditorAccess.CanEditPublicSite` confirms **both** an authenticated Identity session with the `Administrator` role **and** an edit-mode request or preference.
- `?edit=1` and the `Revestik.Public.EditMode` cookie are **UI preferences, never authentication or authorization**. `?edit=0` exits edit mode. The preference cookie is configured `Secure`, `HttpOnly`, and `SameSite=Lax`.
- Editor-specific HTML is marked `Cache-Control: private, no-store` and `X-Robots-Tag: noindex, nofollow`; shared caches and search indexes must not receive administrative editor markup. Independently authenticated API writes remain mandatory even when editor controls appear.
The legacy administrative iframe editor and message bridge were retired in commit `9cbd7d4`; the independent PDF preview iframe is not part of that cleanup.

**Public-release gate:** On 2026-11-26 the owner verified that the public root redirects to `/es` and returns HTTP 200. Anonymous reachability is not formal commercial launch approval; indexing and public authentication changes require separate approval. Public Google login and registration default to disabled in source configuration; enabling either in production requires separate release approval. Production configuration has not been changed by FINAL-03B. Verify actual ingress and anonymous routes; noindex is not access control.

### Search-indexing boundary (SEO-02, local candidate)

Robots directives and sitemap discovery are not authentication, authorization or a guarantee of search-engine behavior. The existing Identity, public visibility, editor, antiforgery, private storage and rate-limit controls remain authoritative. Commercial SEO is opt-in and fails closed on missing/invalid settings or an ineligible host.

- Only eligible anonymous GET/HEAD HTML requests can remove the blocking HTTP robots directive and emit `index,follow`; the final response must match the request-local verified canonical and resolved status. Authenticated pages, editor routes/variants, legal/cart/administrative pages, private data, unsupported queries and errors remain non-indexable. Existing explicit strict editor/error protections remain in place; prelaunch directives are preserved when disabled.
- Images must match a reviewed public endpoint identity with anonymous metadata and no authorization metadata, a canonical path, HTTP 200, an allowed image MIME type, positive content length up to 5 MiB and no Content-Disposition. Only the reviewed Solutions hero version query is permitted; GIF eligibility is limited to catalog routes. The header policy relies on existing endpoint checks and response metadata, not a new byte-level image validator. It does not authorize new access to media or arbitrary files.
- Robots disallows administration and general API crawling, with narrow allowances for reviewed public media. Sitemap XML is generated from eligible public records only, using a validated configured origin. Temporary generation failures return 503 without partial XML or client-visible exception details. Administrative and staged media, private documents, unauthorized requests and unknown resources do not become indexable.
- Host/scheme handling depends on the existing trusted proxy configuration. Never relax proxy trust, cookies, authorization or storage permissions to enable search indexing. Noindex must not be used to protect sensitive information.

See the [SEO-02 acceptance record](SEO-02-LOCAL-ACCEPTANCE.md) for local test evidence; target-specific verification is still required before release.

## Production security controls

Repository-visible controls include secure antiforgery cookies, request rate limiting, HTTPS redirection, HSTS, restrictive response headers, sanitized production exceptions, and explicit reverse-proxy trust configuration. Forwarded-header trust and external OAuth redirects require environment-specific review; do not widen trusted proxies or CORS merely to accommodate a local development issue.

Production Data Protection keys are persisted on a durable private volume and encrypted with a certificate that contains a private key. The API requires the configured durable storage root and certificate material to start in production. Code-level requirements do not independently establish the live certificate lifecycle, backup integrity, or disaster-recovery readiness.

## Sensitive data, images, and file handling

- Do not commit credentials, connection strings with secrets, refresh tokens, customer records, private documents, backups, or local-only configuration.
- Project documents, received-document staging, Gmail synchronization state, and Data Protection keys belong in private storage, not in publicly accessible static files.
- Public catalog media use a separate managed storage area under `RevestikStorage:RootPath/public-catalog/` in production, with pending and active files. The production root must be durable and appropriately permissioned.
- Validate uploaded media content, type, size, and intended role. The public catalog enforces a 5 MiB per-image limit; public reads check the associated product or category's visibility instead of exposing arbitrary storage keys.
- Active public media maintenance requires the Administrator policy. Deletion also requires antiforgery, selected candidates, and an explicit confirmation. Discovery issues short-lived tickets bound to the administrator and the observed file attributes. The server checks current file attributes and references again before deleting and records the confirmation and each result in the security audit. Storage directory permissions must restrict filesystem changes to trusted operators and the API.
- Treat Gmail messages, XML files, uploaded files, and external API responses as untrusted input. Reject unsafe XML behavior, preserve file access scope, and prevent sensitive details from reaching client errors or logs.

## Financial and domain integrity

Authorization alone is insufficient: authenticated users can still request invalid business operations. The API must reject unauthorized state transitions, cross-project references, overpayments, invalid stock movements, and forbidden writes to closed projects. Transactions, database constraints, concurrency safeguards, and server-side validation protect operations spanning multiple records.

## Verification and limitations

For security-sensitive changes, verify anonymous access, authenticated role and resource restrictions, CSRF rejection, OAuth callback and redirect handling, editor-mode gating, cache behavior, public catalog publication filters, rejected writes, audit events, concurrency, and private/public storage boundaries. Re-run relevant automated tests on the exact revision and perform environment-specific smoke checks before any release.

A passing UI smoke test, an HTTP 401 at one route, or green CI does **not** constitute a penetration test or independently audited compliance. Historical test counts are not guarantees for a new revision. See [OPERATIONS.md](OPERATIONS.md), [ARCHITECTURE.md](ARCHITECTURE.md), and the accepted [authentication ADR](adr/002-authentication.md) for related deployment and design responsibilities.

Public cart ownership remains server-scoped. The cart key-width correction (migration 59) was verified locally during FINAL-UX-10; the owner subsequently reported 60/60 applied migrations on 2026-12-08 (see the README). That report is not a fresh production audit. FINAL-UX-10B owner-accepted public Google login, consent, cart isolation, logout and editor access; the 27 HTTP checks included anonymous cart/admin denial, unknown API 404 and prelaunch discovery controls. FINAL-UX-10D passed 1,718 tests and nine cart JavaScript scenarios. The later SEO-02E run passed 1,859/1,859 xUnit tests; it did not repeat the JavaScript scenarios or constitute a penetration test. See the [FINAL-UX-10 release record](FINAL-UX-10-RELEASE-READINESS.md) for evidence and remaining production checks. Production OAuth, CSRF and role/resource boundaries, secrets, storage, recovery, legal review and launch gates still require target-specific acceptance.

## Public customer session controls (FINAL-03B)

Public accounts have exactly one PublicCustomer role; employees have exactly one supported internal role. Mixed, unknown and roleless identities are rejected. Public sessions expire after four hours without sliding renewal. Registration can be closed independently of login. Account deactivation rotates the security stamp, with revocation taking effect at the next Identity stamp validation (configured interval: one minute); an already issued ticket is not necessarily rejected before that validation. Reactivation does not restore the old stamp. The global version is checked on each public cookie validation and public OAuth callback.
