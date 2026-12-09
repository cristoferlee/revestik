# REVESTIK — Architectural Design System

**Version:** 1.0 · Local redesign acceptance record · 2026-12-08

**Status:** Implemented and locally accepted through FINAL-UX-10D; production release not authorized.

**Repository location:** `docs/DESIGN.md`

**Evidence baseline:** `9d4757d1d2a5ecca40b12109ff3582ef8a2eb64b` plus the verified working-tree delta

**Companions:** [Home pilot history](FINAL-UX-01-HOME-PLAN.md) and [FINAL-UX-10 release record](FINAL-UX-10-RELEASE-READINESS.md)

## Implemented system — acceptance update

The sections below preserve the original approved Home specification and its design rationale. Statements about future work, proposed values, scope or authorization in that historical specification do not reopen completed phases. The implemented CSS is authoritative where it differs from a proposal. The redesign now covers all accepted public routes, with shared header/footer and responsive, locale-aware presentation. No new design framework, theme engine or administrative UI redesign was introduced.

| Implemented semantic family | Canonical source |
| --- | --- |
| Brand, surfaces, text and states | `--color-*` in `public.css`, preserving legacy aliases for compatibility |
| Typography | local Manrope; `--font-*`, `--line-height-*`, `--measure-prose` |
| Layout | `--space-*`, `--layout-*` (80rem content max; fluid gutter/section/card gap) |
| Controls and focus | `--button-*`, `--radius-*`, `--control-*`, `--focus-*` |
| Motion | `--motion-*` with reduced-motion overrides |

| Accepted public area | Implemented presentation |
| --- | --- |
| Home | Architectural immersive navigation and hero; featured projects/products; editorial sections and contact/footer |
| Finishes and product details | Shared corporate shell, responsive catalog filters/gallery, product commerce and quantity controls |
| Projects and case studies | Hero-free portfolio; consistent media treatment, independent viewer, image hotspots and linked materials |
| Solutions | Architectural hero and five application types, including kitchen furniture and stone surfaces |
| About / Contact | Corporate editorial presentation, restrained illustrations, direct WhatsApp/contact actions |
| Cart and development registration preview | Scoped corporate layout; preserved cart, auth, consent and proforma contracts |

Use `catalog.css`, `public-projects.css`, `public-about.css`, `public-contact.css` and `public-cart-corporate.css` for their scoped presentation. Keep legacy `public-cart.css`, `public-cart.js`, `public-auth.css` and `public-auth.js` intact unless an independently approved change requires them. Use existing editor hooks, localized content and public authentication; preserve administrator login. Local browser acceptance and the full regression are recorded in the release record. The approved visual direction is not a certification of site-wide WCAG compliance, all device combinations, or production media quality.

## Historical Home specification (2026-11-30)

## 1. Purpose and scope

REVESTIK is a public architectural finishes and construction materials showroom, with a quotation-oriented catalog. The visual identity must feel contemporary, composed, photographic and commercially useful, rather than a generic online shop or administrative dashboard. Home (`/es`, `/en`, `/de`) is the pilot. Reuse patterns on other public routes only after the owner accepts Home visually and technically. Shared header and footer inevitably affect other public routes; this does not authorize redesigning them.

Preserve the authorized logo assets, the existing self-hosted Manrope font, the navy/gold identity, real catalog and project content, all three languages and contextual editing. Use native CSS, Razor SSR and small progressive JavaScript enhancements within the existing .NET 10 host. Do not introduce a new framework, font download, third-party tracking, icon dependency, theme engine or new persistence. The administrative WASM UI is outside scope.

Design principle: one dominant visual focus per section, restrained editorial typography, meaningful whitespace, crisp rectangular controls, photography without artificial magnification, and direct commercial actions. No excessive shadows, gratuitous movement, decorative badges, unrelated stock claims, or fake testimonials.

## 2. Approved design decisions

| Area | Owner-selected direction | Binding characteristics |
|---|---|---|
| Header | B — Architectural Immersive | Transparent over Home hero, white and compact on scroll, language dropdown, animated gold active indicator, editorial mobile navigation. |
| Hero | A — Immersive architectural | Three existing editable slides; photo, title and description change together. Preserve previous/next/pause and existing language-aware content. |
| Featured projects | C — Architectural Showcase | One photographic feature at a time on desktop; adaptive count, no photo zoom on hover, independent viewer, commercial empty state, vertical mobile presentation. |
| Featured products | A — Material Gallery | Up to five products; aligned full-width cart actions, existing per-product carousel, image fallback, truthful cart feedback, no photo zoom. |
| Solutions | A — Editorial Balance | Warm surface, text/photo split, existing editable content and independent viewer. |
| Advantages | A — Minimal Architecture | Four existing editable advantages; restrained SVG icons, subtle entry motion, no heavy shadows or boxed cards. |
| Contact | A — Corporate Invitation | Navy closing section; WhatsApp is the primary commercial action. |
| Footer | A — Corporate Architecture | Logo/brand followed by three information columns, back to top, subtle link interactions. No giant watermark from alternative B. |
| System | Architectural Editorial | Approved palette, Manrope/type scale, spacing, controls/borders/icons, motion and future-compatible token hierarchy. |

Exact CSS values below are the approved conceptual baseline; responsive dimensions and implementation details are subject to browser evidence and technical approval. Proposed copy in chat mockups is illustrative: do not replace saved text, SEO text, logo or media without separate approval. Images shown in design discussions are not evidence of REVESTIK projects or products.

## 3. Token model

Use three layers: brand primitives (recognizable identity), semantic roles (meaning and contrast), and component aliases (only where needed). Adopt existing `public.css` variables where practical, rather than preserving parallel systems. These were conceptual specification names; the implemented token family mapping is recorded in the acceptance update above.

### 3.1 Color

| Semantic role | Value | Use |
|---|---|---|
| brand-primary | `#18222D` | Corporate navy, dark surface, light-surface primary controls |
| brand-accent | `#FFBD59` | Gold, main CTA on dark, decorative accent |
| background | `#FFFFFF` | Main canvas |
| surface-warm | `#F7F5F0` | Editorial sections and neutral media surround |
| text-primary | `#1F2937` | Main text on light |
| text-secondary | `#626A73` | Secondary text on light |
| text-inverse | `#FFFFFF` | Main text on dark |
| text-inverse-muted | `#CBD5E1` | Secondary text on dark |
| link | `#99500A` | Text links and meaningful dark-gold accents on light |
| border | `#E5E7EB` | Decorative separators only |
| border-control | `#838A92` | Meaningful boundaries on light |
| success | `#166534` | Success feedback, with text/icon |
| error | `#991B1B` | Error feedback, with text/icon |

Computed relative-luminance contrast (solid colors, rounded to two decimals):

| Foreground / background | Ratio | Requirement |
|---|---:|---|
| Charcoal / white | 14.68:1 | Normal text AA |
| Charcoal / ivory | 13.47:1 | Normal text AA |
| Stone gray / ivory | 5.03:1 | Normal text AA |
| Deep gold / white | 5.99:1 | Normal text AA |
| Deep gold / ivory | 5.50:1 | Normal text AA |
| White / navy | 16.09:1 | Normal text AA |
| Light stone / navy | 10.83:1 | Normal text AA |
| Navy / gold | 9.71:1 | Normal text AA |
| Control border / white | 3.49:1 | Non-text boundary AA |
| Control border / ivory | 3.20:1 | Non-text boundary AA |
| Success / white | 7.13:1 | Normal text AA |
| Error / white | 8.31:1 | Normal text AA |
| White / gold | 1.66:1 | Forbidden for text |
| Deep gold / navy | 2.69:1 | Forbidden for meaningful text/icons |
| Old muted `#6B7280` / ivory | 4.44:1 | Replace on warm surface |

Use dark text on gold, gold or white on navy, and deep gold on light. Decorative gold lines on white may be low contrast only when they are redundant to a readable active label/underline/state. Use a clearly visible focus ring adapted to the adjacent colors; on photos, use a solid or dual-contrast ring. Verify normal text >= 4.5:1, large text and meaningful non-text boundaries >= 3:1. Disabled controls remain recognizable; never rely on color alone. Solid-color calculations are not page-level WCAG conformance or photo-overlay evidence.

### 3.2 Typography

**Family:** Existing local Manrope variable font; system sans-serif fallback. Primary weights 400, 500, 600, 700; no extra font files. Use fluid sizing in rem with sensible limits; table values are CSS-pixel equivalents at default root size. Maintain user zoom and text reflow.

| Role | Desktop | Mobile | Weight / line height (proposed) |
|---|---|---|---|
| display (Home hero H1) | 56–64 px | 32–40 px | 700 / 1.08–1.15 |
| heading-1 (other page use, future) | 48 px | 32 px | 700 / 1.15 |
| heading-2 | 36–40 px | 28 px | 700 / 1.15–1.25 |
| heading-3 | 24 px | 20 px | 600–700 / 1.25 |
| body | 16 px | 16 px | 400 / 1.5–1.7 |
| small | 14 px | 14 px | 400–600 / 1.5 |
| caption / eyebrow | 12 px | 12 px | 600–700 / 1.4 |

Readable line length around 60–75 characters for prose; hero headings shorter. Prefer sentence case for actions, restrained letter spacing for short eyebrows. Use a single H1 in SSR, then meaningful H2/H3 hierarchy. Do not change editorial text solely to fit a width. Allow ES, EN and DE to wrap naturally (including long German words and long account identifiers).

### 3.3 Layout and spacing

Primitive spacing steps: **4, 8, 12, 16, 24, 32, 48, 64, 80, 96 px**. Proposed content max 1280 px (existing 1250 px; verify change against common layout). Desktop gutters 32–48 px; mobile 16–20 px. Section rhythm 80–96 px desktop, 48–64 px mobile. Card gap 16–24 px. Use flexible grid tracks; avoid fixed text heights, blank placeholders and page-level horizontal overflow. Full-bleed photo and color bands may extend beyond the content shell.

Header expanded 84 px, compact 64 px proposed; prevent layout shift when switching state. Hero desktop target 560–640 px subject to actual content; use content-aware minimums instead of clipping. Mobile: adapt to available height and text, avoid hiding the primary CTA or controls. The exact breakpoints will follow content, not device labels.

### 3.4 Controls, shapes, icons

| Role | Treatment |
|---|---|
| Primary action on light | Navy fill, white text |
| Primary action on dark | Gold fill, navy text |
| Secondary action on light | Navy border/text, transparent or white fill |
| Secondary action on dark | White border/text, verified backdrop |
| Editorial link | Deep gold on light, gold on dark; visible underline or arrow/focus treatment |
| Icon button | Clear label, visible focus, >=44 px target goal |
| Media | Square corners (0 px); no heavy shadow |
| Buttons | 2 px radius, target 44–48 px minimum height |
| Small controls | 4 px radius; never reduce hit area to match icon size |
| Existing dialogs | Up to 8 px radius if compatible with current viewer/editor |

Provide normal, hover, focus-visible, active, disabled, loading, success and error states as applicable. Use shared SVG stroke style, typically 20–24 px for controls and 28–36 px for advantages; decorative icons hidden from accessibility tree. Text label and/or accessible name remains mandatory. No new icon package. Keep account/cart, editor and viewer controls accessible and distinct.

### 3.5 Motion

| Role | Duration |
|---|---|
| fast | 150 ms |
| normal | 200 ms |
| medium (header/menu) | 300 ms |
| slow (entry) | 450–600 ms |
| carousel transition (Hero) | 600–900 ms |

Durations are targets; existing Hero rotation interval is 6000 ms and remains unless separately approved. Prefer opacity/transform for small visual feedback; do not scale photographic assets. No autoplay for project showcase or per-product galleries. Preserve the Hero pause action and focus/hover/visibility/reduced-motion behavior. Entry motion is enhancement: content is visible without JS, without IntersectionObserver and with reduced motion. No scroll hijacking, heavy parallax, perpetual decorative animation or focus loss. Back-to-top respects reduced motion.

## 4. Home section specification

### 4.1 Header — Architectural Immersive

Desktop: authorized logo left, five primary links center, existing account/cart, language selector and WhatsApp right. At Home top, overlay the Hero with an adequate contrast scrim; use an approved light logo variant or the original on a contrast-preserving surface. Do not recolor or regenerate the logo without approval. After scroll, change to white with dark text and compact height. Preserve stable reserved layout, anchor offsets, focus and active indicator. On non-Home pages retain a readable conventional white header; do not apply transparency over unrelated content.

Mobile: logo, cart and menu trigger visible; account, full navigation, locale links and contact available in editorial menu. Keep actual session-dependent account and administration conditions, login return paths, logout, cart count and error feedback. Language dropdown uses actual locale URLs, supports keyboard/escape/outside close, and preserves a non-JS navigation path. Menu does not trap focus unless designed as a modal; Escape closes the open surface and returns focus only when appropriate. Editor controls and dialogs must remain above/independent of header.

### 4.2 Hero — Immersive dynamic

Full-width architecture photograph with localized scrim, left-aligned editable heading/description and two CTAs. Preserve three existing slots and dynamic copy; first slide is present in SSR, with stable H1 and existing SEO metadata. Existing links, media URLs/versioning and editor anchors are preserved. Gold primary link to Finishes; white-outline secondary commercial contact. Place progress/current slide and prev/next/pause below the copy without overlaying navigation. Photos can crop for ambience only with approved composition; avoid intrinsic upscaling and keep legibility for all slides. Preserve decorative image semantics. Do not replace media/copy from design examples.

### 4.3 Featured projects — Architectural Showcase

Desktop: one featured project at a time, broad photograph, distinct real category/name/description and detail link; manual previous/next/current count if >1. For one item, no redundant controls. For zero successful published items, show localized invitation to discuss a project; distinguish actual load failure with retry/navigation message. Mobile: vertical project cards, all available featured projects reachable without forced horizontal swipe. Tablet transition based on actual content. Desktop carousel must not create new fetches for project records, hide SEO links from the SSR document, break the editor or couple navigation to viewer action. No autoplay. Preserve the existing published-only featured reader, order and result limit; do not add arbitrary projects or reorder by assumed value. Independent photo viewer remains usable and returns focus. Never enlarge a low-resolution source to simulate a panorama; show the full source centered with a neutral surround if needed. Desktop/mobile behavior is the proposed reconciliation of the approved Showcase and vertical mobile requirements; confirm in the real prototype.

### 4.4 Featured products — Material Gallery

Up to five existing selected/automatic products, preserving source order and image count. Target 5 columns desktop, 3 tablet, 2 mobile, 1 when necessary at 320 px or long labels. Reduce columns for smaller item counts; do not fill missing slots with dummy records. Product images retain independent manual galleries; later photos request only on demand, first photo retains lazy loading. Image and title link to actual product detail. Full-width add-to-cart actions align without truncating titles; display the same localized labels, meaningful loading and confirmed success/error using existing cart logic. Keep current authentication rules and guest storage behavior. No duplicate requests or optimistic false success. No invented price, description, category, promotion or availability. Preserve real alt text and keyboard control names.

Product packshots: contain within neutral surface, no cropping of labels or packaging. Ambient photography: crop only if composition is safe and does not misrepresent material. Default to contain when reliable image type is not available from existing data. Do not introduce image-classification schema. Broken images get a localized neutral placeholder, stable layout and no retry loop; preserve detail and cart actions if allowed. Root causes of existing media 404s belong to the separate SQL workstream and must not be investigated or changed here.

### 4.5 Solutions — Editorial Balance

Warm ivory band, heading/description and actual Solutions link on left, approved existing photo on right. Desktop balanced split with whitespace; mobile stack text then photo. Preserve current versioned media, localized copy, independent viewer, editor slot and fallback. No new service claims or photos. No artificial magnification.

### 4.6 Advantages — Minimal Architecture

White surface, four existing editable advantage titles/descriptions. Four columns at wide widths, two where appropriate, one for narrow/reflow. Gold-toned accessible SVG icons, fine separators, no enclosed cards or shadows. Icon-to-slot associations proposed from current default titles (attention, materials, project focus, communication); icons are decorative, not a replacement for edited text. Subtle optional entry animation without delayed access.

### 4.7 Contact — Corporate Invitation

Dark navy section; existing editable heading and description, gold WhatsApp action using existing configured contact component and availability logic. Optional secondary link to existing Contact page as shown in mockup, pending technical approval; no form, new endpoint or invented guarantee. Accessible spacing and wrap on mobile. Keep the owner's approved commercial copy; mockup slogans are not publication instructions.

### 4.8 Footer — Corporate Architecture

Continue navy, separated by a fine rule. Authorized brand/wordmark, back-to-top control, three columns for navigation, contact and legal information. Preserve every actual contact detail (telephone, email, address, location, coverage, hours), legal message/conditional links, translations and copyright. On mobile stack columns with clear headings; no required horizontal scrolling. Language links, if repeated here, reuse current locale routing. Do not enable development-only legal links in production or change the legal release gate. Use readable gold link hover and visible focus; back-to-top works without JS. No giant watermark (Footer B not selected).

## 5. Responsive, accessibility and media acceptance

Review 320, 375, 390, 430, 768, 1024, 1280, 1440, 1920 and at least one wider viewport (proposed 2560), across ES/EN/DE. Check browser zoom 200% and reflow equivalent to 320 CSS px. Use actual content and long labels; check guest, public customer, administrator/editor states. Confirm native keyboard navigation, screen-reader names and announcements, touch targets, focus return, contrast on every slide, reduced motion, no clipped actions and no layout overflow. Test no-JS baseline: SSR content, real links, menu/locale fallback, project links, first product image and contact remain accessible; do not claim interactive cart/editor works without its existing JS.

Images must remain proportional, with intrinsic-size caps where source dimensions are available. The current preview DTO does not expose cover dimensions; prefer safe client-side sizing from loaded intrinsic dimensions or natural-size media constraints, not additional SQL/metadata calls. No upscaled exports or automatic destructive media actions. Keep lazy images and reserve stable layout space. Record actual image requests and downloaded bytes; first Hero image has priority, other images must not acquire new high priority. Any optimization of current eager Hero images is a separately measured refinement within the approved plan, not a new pipeline.

## 6. Reuse and future themes

Candidates after Home acceptance: shared header/footer, language disclosure, section heading, action styles, Project Showcase, product card/media controls, image fallback, existing viewer, editorial split, advantage item, contact CTA. Do not extract all candidates immediately; reuse actual existing components and create a new abstraction only when it reduces duplication and preserves boundaries.

Future theme architecture: immutable brand identity plus approved semantic/component aliases; any configurable palette, scale, radius, motion or density must use a bounded allowlist and contrast checks. LLM suggestions would be proposals subject to owner approval; never arbitrary CSS/HTML/JS, runtime code execution, security changes or database access. No theme engine, LLM integration, campaign editor, database fields, configuration UI or external API in this release.

## 7. References and provenance

- Owner-approved choices from the design conversation, 2026-11-30; screenshots are desktop evidence only.
- Repository: [AGENTS.md](https://github.com/cristoferlee/revestik/blob/9d4757d1d2a5ecca40b12109ff3582ef8a2eb64b/AGENTS.md), [Home.razor](https://github.com/cristoferlee/revestik/blob/9d4757d1d2a5ecca40b12109ff3582ef8a2eb64b/src/Revestik.Public/Components/Pages/Home.razor), [PublicLayout.razor](https://github.com/cristoferlee/revestik/blob/9d4757d1d2a5ecca40b12109ff3582ef8a2eb64b/src/Revestik.Public/Components/Layout/PublicLayout.razor), [public.css](https://github.com/cristoferlee/revestik/blob/9d4757d1d2a5ecca40b12109ff3582ef8a2eb64b/src/Revestik.Public/wwwroot/css/public.css).
- Design method: Taste, Website Design, Awesome DESIGN.md (bundled static BMW study: restrained rectangular controls, photography, hierarchy), Web App QA Release Copilot. No borrowed brand assets, copy or live-site claims.
- Original pilot specification retained for provenance. See the current release record for verified local acceptance and remaining production-specific checks.
