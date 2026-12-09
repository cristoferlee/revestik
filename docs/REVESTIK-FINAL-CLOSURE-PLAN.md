# Revestik — Final closure plan

**Baseline:** 2026-11-26, `68638b8118c9583662a85599736031eea080b365`. FINAL-02A decisions accepted; implementation of each remaining block requires separate approval. This document does not authorize launch.

## Current local closure status — 2026-12-08

The public redesign is locally accepted through FINAL-UX-10D. FINAL-UX-10E prepares the documentation-only candidate; verify its exact manifest before accepting it. The [FINAL-UX-10 release record](FINAL-UX-10-RELEASE-READINESS.md) is the current source for acceptance evidence and release gates. Preserve the historical decisions below; the following reconciliation applies to their local scope only.

| Original block | Current disposition |
| --- | --- |
| FINAL-02B | Documentation synchronization prepared in 10E; local extraction/verification and separate Git approval remain open. |
| FINAL-03A | COMPLETED locally: cart key migration 59 applied and verified; production schema and recovery review remain open. |
| FINAL-03B | Local public sign-in, cart import, logout and consent owner-accepted; automated regression passed. Production OAuth/configuration acceptance remains open. |
| FINAL-03C | Existing bounded media processing and maintenance retained; regression passed. Production media consistency, near-limit Linux upload/capacity and overlap/rollback acceptance remain open. |
| FINAL-03D | Local ES/EN/DE, SEO prelaunch policy and HTTP gates verified. Legal review, accessibility assessment beyond available evidence, production configuration and indexing approval remain open. |
| FINAL-04 | Local public commercial/browser acceptance and integrated regression complete. Production operational smoke remains open; do not infer every administrative workflow was manually exercised. |
| FINAL-05 | CLOSED — NO CHANGE for the 10C performance audit; optional media query consolidation and test-memory improvements transferred to backlog. No new architecture or optimization work authorized. |
| FINAL-06 | Local Release candidate regression passed; Git, CI, exact Linux artifact, recovery, production deployment/smoke and launch approvals remain separate. |

## Historical closure plan — 2026-11-26

## Closed scope

- Persistent publication, SQL-independent public reads and PDF (OPT-03A/B, OPT-04/08): CANCELLED. SQL remains authoritative.
- Additional CDN/Cloudflare and ACA downsizing: CLOSED — NO CHANGE; experimental benchmark cancelled and cleaned up.
- Legacy iframe editor and previous administrative domain: COMPLETED. Preserve independent PDF preview.
- SQL health hotfix, migration to S0 and Azure audit: COMPLETED within recorded evidence; see Azure checkpoint.
- Historical Git staging/push obligations for already committed features: SUPERSEDED by current main; final acceptance not implied.

## Original remaining scope (historical)

| Block | Acceptance / evidence required |
| --- | --- |
| FINAL-02B | Review documentation-only diff, preserve history, verify links and separately authorize commit/push. |
| FINAL-03A | Resolve PublicCartItems clustered key width while preserving FK, uniqueness, ownership, concurrency and existing data. Review migration and rollback; production application separately approved. |
| FINAL-03B | Decide and implement explicit public login/registration controls, returning-account behavior, employee isolation and revocation; verify anonymous/customer A/customer B/employee/admin, CSRF, OAuth redirects, cache and abuse protections. Reuse existing SQL ownership tests. |
| FINAL-03C | Define bounded image optimization, formats/limits and invalid-image handling; preserve visibility and media associations. Replace scheduled active orphan deletion with administrator-confirmed maintenance, revalidate references and concurrency before deletion. Temporary upload cleanup may remain automatic. Verify storage and safe failure behavior. |
| FINAL-03D | Obtain approved privacy/cookie/terms content and legal review; controlled SEO/indexing, canonical/robots/sitemap, public 404 and maintenance behavior; ES/EN/DE and accessibility acceptance. Noindex is not access control. Confirm actual prelaunch access posture. |
| FINAL-04 | Verify administrative commercial workflows, writes and invariants, public pages including Finishes, editor, guest/cart/PDF, responsive layouts and dashboard freshness. Assess existing cache before changing refresh behavior. |
| FINAL-05 | Evidence-driven duplicate/dead-code review, dependencies and maintainability; preserve business/security rules, verify each bounded change. No rewrite or deletion based only on search matches. |
| FINAL-06 | Exact candidate build/regression/security checks, recovery procedure and evidence (SQL PITR and file recovery gaps), independent backups, deployment/rollback plan, production smoke and explicit launch/indexing approval. |

## Workflow and limitations

### FINAL-03B and FINAL-03C pre-commit checkpoint (2026-11-26)

The candidate is based on `88c86b9532c24c915857063ef14baf266d20bbfd`. FINAL-03B implements public login and registration controls, session isolation and revocation, and administrator management of public customer accounts. FINAL-03C implements bounded WebP processing and administrator-confirmed active orphan deletion. Scheduled maintenance cleans expired pending files without querying SQL.

Local evidence includes 1,492 passing integrated Release tests with zero failures or skips and 164 passing focused catalog, project and proforma tests. The pre-commit Release rebuild produced zero warnings and errors. Its focused run passed all 15 tests with zero failures or skips, including the post-regression-start files covering optimization and PDF decoding, authorization and antiforgery, and SQL reference revalidation and repeated deletion. The Linux image built locally and loaded both native libraries. EF reported no pending model changes. Gitleaks found no secrets in the candidate tree.

The production baseline at the top of this document remains the last recorded production evidence. The combined candidate awaits Git synchronization and separate release approval.

- Run browser and visual smoke tests for account administration, public authentication and cart return, media upload and publication, and orphan discovery and deletion.
- Measure peak memory and processing behavior with representative near-limit uploads on Linux under a 1 GiB memory limit and 0.5 vCPU.
- Verify Azure revision overlap safety. The media lock is process-local, and the previous revision can still run scheduled active-media cleanup while it is live.
- Validate rollback using an API revision that reads both legacy GUID and new GUID.webp media keys.
- Complete real Google OAuth acceptance under an approved configuration, covering returning customers, registration controls, return paths and employee access.

Use terminal states from AGENTS.md. Transferred blocks are tracked only here, not as separate obligations. Historical test counts are evidence for their exact baseline. Existing public cart SQL ownership tests and media cleanup tests are not proof of complete release acceptance. Do not silently cancel remaining requirements; record a specific owner decision if any scope becomes unnecessary. No automatic code changes, commit, push, migration, deploy, DNS, OAuth or indexing authorization. Routine cost and capacity observation is operational maintenance, not an unfinished feature.
