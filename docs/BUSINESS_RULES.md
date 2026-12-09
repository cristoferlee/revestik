# Business rules and critical invariants

> Normative baseline condensed from `docs/product/business-rules.md` and `docs/projects/business-rules.md` at commit `b105a52e3ebd48a3ab4415389a93c9d1b651b76d`. Rule identifiers are preserved for traceability. Historical descriptions of implementation status are not current verification; current source and tests prevail.

Rules below retain the original scope and qualifiers. Changes to normative behavior require explicit approval and tests.

## Public website, catalog and editor rules (verified source: 2026-11-10)

This section documents behavior implemented in `main` at commit `581aef9c99ddb7bbc1fffcbe49ec924699c980a2`. It does **not** establish that the public website has been launched or that all database migrations have been applied in production. These rules supplement the existing internal business rules below; they do not supersede inventory, sales, purchase, project or fiscal invariants.

**PUB-001 — Public products and inventory products are independent.** `PublicCatalogProduct` is not the internal `Product` entity. Publishing, editing, deleting or displaying public products does not itself change stock, FIFO cost layers, quotations, sales, purchases or internal pricing.

**PUB-002 — The classification taxonomy is shared.** Public products use the existing `ProductCategories`, `ProductSubcategories` and units-of-measure catalog, rather than maintaining a second category hierarchy. Category and subcategory administration belongs in **Configuration → Product catalogs**. Legacy public category/subcategory write endpoints reject attempts to recreate a separate catalog.

**PUB-003 — A public product belongs to one shared category through its subcategories.** The API accepts 1–30 distinct subcategory associations, all from the same category. Internal inventory products may have no subcategory. Subcategory relationships and the active selling-unit catalog are validated on the server.

**PUB-004 — Public visibility is separate from internal activation.** Public catalog queries require published, non-archived public products and eligible category/subcategory public slugs. Internal `IsActive` on categories/subcategories is not itself the public publication switch. Changing classification visibility must not silently change a public product's `IsPublished` flag. Anonymous product, category and image endpoints apply visibility checks on the server.

**PUB-005 — Spanish content is required.** Product submissions require an `es` translation containing a name and description. English (`en`) and German (`de`) are optional. The API enforces allowed languages, field lengths and unique translation language codes.

**PUB-006 — Public price is optional.** When present, it must be non-negative, use `CRC` or `USD`, and reference an active registered selling unit. No price means no currency value is supplied. Public prices do not derive automatically from private inventory cost or price records.

**PUB-007 — A public product's URL slug is stable.** Creation derives a unique slug from the mandatory Spanish product name. Editing the product name does not silently change an existing URL slug.

**PUB-008 — Creation and publication require explicit administrator confirmation.** In the current create endpoint, the confirmed create operation validates the complete submission, commits staged images and **creates the product already published** (`IsPublished = true`). There is no persistent product-draft entity. Do not document a separate unpublished-create step as the default behavior. Existing products support explicit publish/unpublish actions subject to version checks and publication prerequisites.

**PUB-009 — Images have constrained roles and lifecycles.** A newly created public product requires exactly one cover and at most five images in total, including its gallery. Supported product media are JPEG, PNG and WEBP, validated server-side, with a maximum upload size of 5 MiB. Uploaded files are staged before the confirmed transaction. A category's primary hero may support an animated GIF only with a valid static fallback from the same category; GIF is not a general product-gallery format.

**PUB-010 — Public reads do not expose unpublished media.** Anonymous catalog image retrieval checks the public visibility of the owning product or category. Product-detail responses additionally require a cover image. Administrative image access is a separate protected endpoint family.

**PUB-011 — Public deletion is not internal product archival.** An authorized delete permanently removes the public catalog product and its public associations, and removes its slug from manually selected Home featured products. The operation uses transactional database changes and then cleans up owned media. It must not delete an unrelated inventory product or media referenced as another record's fallback.

**PUB-012 — Public content writes are server-authoritative.** `/api/admin/public-catalog` and `/api/admin/public-site/*` require administrator authorization; mutable operations validate CSRF where configured, input requirements and concurrency versions. Public read endpoints are separately anonymous. UI visibility, `iframe` messaging or client JavaScript cannot grant privileged authority.

**PUB-013 — Edit-mode preference is not authorization.** The public site's `?edit=1` / `?edit=0` request and secure session preference cookie control presentation intent only. Each editor render still requires a valid authenticated Identity session, the `Administrator` role and an eligible public route; the API separately authorizes writes. The legacy administrative iframe editor and message bridge were retired in commit `9cbd7d4`; the independent PDF preview iframe is not part of that cleanup.

**PUB-014 — Home and Finishes hero content is separate.** Home uses stored hero slots 1–3; Finishes (`Acabados`) uses slots 4–6 in the same table and presents its own page-relative slots 1–3. Updates to one page must not overwrite the other page's hero content.

**PUB-015 — Home featured products must remain visible.** Up to five manually selected slugs are displayed in the configured order, excluding products that no longer pass public visibility and cover-image checks. With no manual selection, the current API automatically selects up to five eligible products ordered by `DisplayOrder` and ID. Saving a previously selected unpublished product is rejected; this is a known editor UX case, not an authorization bypass.

**PUB-016 — The public launch is a separate release decision.** On 2026-11-26 the owner verified that the public root redirects to `/es` and returns HTTP 200. Anonymous reachability is not formal commercial launch approval; indexing and public authentication changes require separate approval. Administration remains protected by Identity and server-side policies.

Implementation references: `src/Revestik.Api/Endpoints/PublicCatalog/`, `src/Revestik.Api/Services/PublicCatalog/PublicCatalogVisibility.cs`, `src/Revestik.Public/Hosting/PublicEditorAccess.cs`, and relevant SQL integration/authorization tests under `tests/Revestik.Api.Tests/PublicCatalog/`.

## CUS rules

**CUS-001 — Customer name is required.**

**CUS-002 — Customer identification type is required.**
Supported types are `PhysicalPerson`, `LegalEntity`, and `Dimex`.

**CUS-003 — Customer identification number is required.**

**CUS-004 — Physical person identification format.**
Exactly 9 digits and must not begin with `0`.

**CUS-005 — Legal entity identification format.**
Exactly 10 digits.

**CUS-006 — DIMEX identification format.**
11 or 12 digits and must not begin with `0`.

**CUS-007 — Customer identification must be unique.**
Uniqueness is protected by the database and translated into application behavior.

**CUS-008 — Customer email is required.**

**CUS-009 — Customer phone number is required.**

**CUS-010 — Customer structured location is required.**
Province, canton, district, and additional address information are required by the current customer contract.

**CUS-011 — Customers have an active state.**

**CUS-012 — Customer delete behavior is deactivation.**
The persisted customer record is retained.

**CUS-013 — Customer timestamps are server controlled.**

**CUS-014 — Customer listings are paginated and deterministically ordered.**

**CUS-015 — Customer listings support implemented filters/search.**
**---**


## DAT rules

**DAT-001 — Frontend validation is not authoritative.**

**DAT-002 — Database constraints protect critical invariants.**

**DAT-003 — Persistence entities are not the public HTTP contract.**
Shared request/response models define the client/API contract.

**DAT-004 — Critical state transitions must be atomic.**
Operations that combine multiple dependent persistence changes must succeed or fail as a single transaction where partial completion would corrupt business state.

Inventory consumption, sale-void inventory restoration, and Purchase-to-Inventory receipt are examples of this rule.

**DAT-005 — Historical operational records should not be physically rewritten without an explicit business rule.**
Historical transactions, movements, payments, and inventory provenance are retained where traceability is required.

**---**


## AUTH rules

**AUTH-001 — Application access is protected by default.**

**AUTH-002 — Authorization restricts privileged operations.**

**AUTH-003 — Mutable authenticated requests require antiforgery protection.**
**---**


## QUO rules

**QUO-001 — A quotation belongs to an existing active customer.**

**QUO-002 — Quotation lines may use registered or manual products.**

**QUO-003 — Product values may assist commercial entry.**
Product-provided values are starting values for the active commercial line and remain editable according to the workflow.

**QUO-004 — Quotation quantities may be decimal.**

**QUO-005 — Quotations do not modify inventory.**
Creating, modifying, issuing, reissuing, or converting a quotation does not itself reserve or deduct inventory.

**QUO-006 — CABYS is optional in commercial quotations.**

**QUO-007 — Quotation prices are IVA-inclusive when tax applies.**
Supported rates are currently 0% and 13%.

**QUO-008 — Server calculations are authoritative.**

**QUO-009 — Quotation lines support percentage or fixed discounts.**

**QUO-010 — Quotations support additional charges.**

**QUO-011 — Quotation numbers are backend generated.**
Format:

```text

COT-000001

```

The numeric portion is generated through SQL Server sequence infrastructure.

**QUO-012 — Saved quotations preserve identity.**
Editing or reissuing preserves the quotation ID and COT number.

**QUO-013 — Quotations are persisted server-side.**

**QUO-014 — Quotation PDFs are generated by the backend.**

**QUO-015 — Quotations support CRC and USD.**

**QUO-016 — Quotations support Draft and Issued states.**
No additional persisted quotation status should be assumed.

**QUO-017 — Issued quotations store a customer snapshot.**

**QUO-018 — Quotation history is searchable and paginated.**
History supports search and the implemented date/status/currency filters.

**QUO-019 — Issued quotations may be converted into a Sale Draft.**
Conversion creates a Sale linked by `SourceQuotationId`.

**QUO-020 — Converting a quotation does not delete it.**
The quotation remains historical after conversion.

Its converted presentation is derived from the linked Sale rather than from a separate persisted `Converted` quotation status.

**---**


## SAL rules

**SAL-001 — A sale belongs to an existing customer.**
A Sale references a customer through `CustomerId`.

**SAL-002 — A sale may be created directly or from an issued quotation.**
`SourceQuotationId` is optional for direct sales and populated for quotation conversions.

**SAL-003 — Sales support Draft, Issued, and Voided states.**

**SAL-004 — A Draft does not have an official VEN number.**
The Sale number may remain null while the Sale is Draft.

**SAL-005 — VEN is assigned when the sale is issued.**
Format:

```text

VEN-000001

```

The number is generated by the backend through SQL Server-backed sequence infrastructure.

**SAL-006 — VEN generation must remain unique under concurrency.**
Concurrent generation is protected by the SQL Server sequence and verified by integration tests.

**SAL-007 — Issued sales store a customer snapshot.**
The issued document is not rewritten by later customer changes.

**SAL-008 — Sales support manual and registered-product lines.**
`ProductId` is optional.

**SAL-009 — CABYS is optional for the current internal sale workflow.**
Direct fiscal-document requirements are outside the current Sales scope.

**SAL-010 — Sales support CRC and USD.**

**SAL-011 — Sale monetary calculations are server authoritative.**

**SAL-012 — Sale prices use the implemented IVA-inclusive calculation model.**
Supported tax rates are currently 0% and 13%.

**SAL-013 — Sales support line discounts and general discounts.**
Discount rules prevent invalid values such as percentages over 100% or fixed line discounts exceeding the line gross amount.

**SAL-014 — Sales support additional charges.**

**SAL-015 — Issued and voided sales may have an internal PDF.**
Draft sales do not expose the official internal sale document.

**SAL-016 — Sales expose paid and outstanding balances.**
Balance states are:
* `Pending`
* `PartiallyPaid`
* `Paid`

**SAL-017 — Sales support partial and full payments.**
Supported methods currently include:
* Cash
* Sinpe
* BankTransfer
* InternationalTransfer
* Card
* Other

**SAL-018 — Payment history is preserved.**
Voiding a payment does not physically delete its historical record.

**SAL-019 — Payment voiding requires a reason.**

**SAL-020 — Sale voiding requires a reason.**
The sale remains historical as `Voided`.

**SAL-021 — Direct sale voiding must respect active-payment rules.**
The workflow prevents a simple sale void while active payments remain unresolved.

**SAL-022 — Corrections use replacement sales.**
A correction/replacement does not overwrite the original issued sale.

The original sale is retained as historical and linked to a new replacement Draft.

**SAL-023 — Replacement Drafts are editable.**
The new Draft may be reviewed and corrected before issue.

**SAL-024 — A replacement receives a new VEN when issued.**
The replacement does not reuse the original VEN.

**SAL-025 — Sales history is searchable and paginated.**
Current list behavior supports the implemented search, date, status, balance-status, and currency filters.

**SAL-026 — Sales expose per-currency commercial summaries.**
Summary data includes sold, collected, outstanding totals, and sale counts.

**SAL-027 — Sales are internal commercial documents, not fiscal electronic invoices.**
Revestik does not currently sign or submit Costa Rican electronic invoices.

**SAL-028 — Issued product-linked sales consume inventory.**
When an issued sale line references an inventory-managed product, the corresponding physical inventory quantity is consumed.

Manual sale lines that are not linked to an inventory product do not create inventory movements.

**SAL-029 — Draft sales do not consume inventory.**
Inventory is affected by the valid sale-issue operation rather than by Draft creation or editing.

**SAL-030 — Sale inventory consumption uses FIFO.**
Available inventory cost layers are consumed in first-in-first-out order.

**SAL-031 — Sale issue may not create negative inventory.**
The system does not fabricate negative stock to satisfy a product-linked sale.

If sufficient tracked inventory is not available, the inventory-backed operation must not represent unavailable stock as if it existed.

**SAL-032 — Voiding a sale restores the exact inventory originally consumed.**
Sale voiding restores quantities to the same FIFO cost layers consumed by the original sale.

The system does not create an unrelated replacement cost layer for this reversal.

**SAL-033 — Inventory reversal is traceable to the original sale movement.**
Reversal inventory movements preserve provenance through the original inventory movement they reverse.

**SAL-034 — Sale inventory reversal is idempotency-protected.**
The same original inventory consumption cannot be restored more than once.

If the original consumption state no longer supports a valid reversal, the operation must fail rather than corrupt inventory.

**---**


## INV rules

**INV-001 — Inventory represents physical materials only.**
Services, transportation, installation, and other commercial charges do not create inventory stock.

**INV-002 — Inventory uses a configurable product catalog.**
Products may be organized through configurable categories.

The catalog is intentionally suitable for a relatively small business inventory and does not require an internal SKU for every product.

**INV-003 — CABYS belongs to the product definition but does not uniquely identify a product.**
CABYS values may be shared by multiple products.

Product identity is not defined by CABYS alone.

**INV-004 — Inventory and commercial units may differ.**
A product may define a physical inventory unit and a commercial unit.

Conversion rules determine how commercial quantities map to physical inventory quantities.

**INV-005 — Whole inventory units are enforced where required.**
Products configured as requiring whole physical units cannot persist invalid fractional physical quantities.

Products that legitimately support fractional physical quantities may do so according to their unit configuration.

**INV-006 — Physical stock is the source of truth for inventory availability.**
Tracked inventory quantity represents physical availability.

Commercial presentation units do not replace the underlying physical quantity.

**INV-007 — Initial stock creates inventory history.**
Initial stock is represented through inventory movements rather than by silently assigning an unexplained quantity.

**INV-008 — Real stock changes create inventory movements.**
Stock changes must be represented through traceable inventory movement records.

Inventory history is not reconstructed solely from the current product stock value.

**INV-009 — Inventory movements are historical records.**
Persisted inventory movements are retained for traceability and are not treated as disposable current-state rows.

**INV-010 — Inventory cannot become negative.**
Tracked physical inventory may not be reduced below zero by a valid inventory operation.

**INV-011 — Manual inventory increases and decreases require explicit operations.**
Manual adjustments are represented through dedicated inventory operations and corresponding movement history.

**INV-012 — FIFO is the inventory consumption method.**
Inventory decreases that require cost-layer consumption use FIFO.

**INV-013 — Inventory cost layers preserve source cost history.**
Cost layers represent the historical cost source associated with inventory quantities.

Existing historical cost values should not be rewritten simply because a newer product cost becomes available.

**INV-014 — Product CurrentCost is a current reference, not a rewrite of historical cost.**
The product's current cost may reflect a current or latest known cost reference.

It does not replace the historical unit cost attached to existing inventory layers.

**INV-015 — Unknown inventory cost may exist explicitly.**
Inventory quantity may exist with an unknown historical unit cost where the original cost was unavailable.

Unknown cost must remain visible rather than being silently replaced with an invented value.

**INV-016 — Unknown inventory costs may be resolved explicitly.**
An unknown cost layer may receive a resolved cost through the dedicated cost-resolution workflow.

The original `UnitCost` source remains unchanged.

Resolved cost information is stored separately together with resolution metadata.

**INV-017 — Effective inventory cost uses the original cost when available.**
Where an original `UnitCost` exists, it remains authoritative for that cost layer.

A resolved cost is used only when the original historical cost was unknown.

**INV-018 — Physical counts are explicit inventory operations.**
Physical inventory counts are represented as dedicated records rather than directly overwriting product stock without history.

**INV-019 — Physical-count differences create traceable adjustments.**
When counted stock differs from system stock, the resulting adjustment is represented through inventory movement history linked to the physical count.

**INV-020 — Physical-count updates respect lifecycle state.**
Physical counts have explicit workflow status and cannot be mutated arbitrarily once their lifecycle no longer permits the requested change.

**INV-021 — Product deactivation does not destroy history.**
A discontinued product remains persisted and may continue to appear in historical records.

**INV-022 — A discontinued product may be reactivated.**
Reactivation is available while the product has not been permanently archived from normal product workflows.

**INV-023 — “Permanent deletion” in the product UI is logical archival.**
The user-facing permanent-delete action does not physically remove the product row from the database.

Instead:

```text

IsDeleted = true

IsArchived = true

```

The product is permanently removed from normal product workflows while historical records and references remain preserved.

**INV-024 — An active product must be discontinued before permanent archival.**
A product must first enter the discontinued state before the permanent archival action is accepted.

**INV-025 — Archived products are excluded from normal product listings.**
Archived products do not appear in Active, Discontinued, or All normal product catalog views.

**INV-026 — Archived products cannot be reactivated through the normal product workflow.**
Permanent archival is intentionally final from the normal product-management perspective.

**INV-027 — Historical references do not block archival.**
A discontinued product may be archived even when it has historical sales, quotations, inventory movements, cost layers, or physical-count references.

Archival preserves those records rather than deleting them.

**INV-028 — Product-linked sale entry uses registered product inventory information.**
When a sale line is linked to a registered product, inventory identity and quantity conversion rules come from the registered product.

**INV-029 — Product-linked sale values protect inventory consistency.**
Inventory-relevant product information used by the sale workflow is not treated as arbitrary free-form inventory data.

**INV-030 — Inventory operations requiring multiple related changes are atomic.**
Operations such as FIFO consumption, sale reversal, physical-count adjustment, and other critical transitions must not leave partially applied inventory state.

**INV-031 — One physical inventory location is currently assumed.**
The current Inventory domain represents one warehouse/stock location.

Multi-warehouse allocation is not part of the current implementation.

**INV-032 — Purchase processing is not owned by Inventory.**
Inventory owns physical stock behavior.

Supplier records, Purchase lifecycle, Accounts Payable, received Electronic Documents, email ingestion, and XML parsing remain outside the Inventory domain.

Inventory receives valid stock-entry effects through explicit Purchase receipt operations.

**---**


## SUP rules

**SUP-001 — Supplier names are unique.**
Supplier names are unique in the Supplier domain.

Product names are not treated as a global unique inventory identity rule.


## PUR rules

**PUR-001 — Purchases own supplier and purchase workflows.**
The Purchases domain owns supplier association, Purchase records, Purchase lines, cash/credit conditions, due dates, Purchase payments, Accounts Payable behavior, and supplier Purchase history.

**PUR-002 — A Purchase does not automatically modify Inventory.**
Creating or editing a Purchase does not silently mutate stock.

Inventory effects occur through the explicit Purchase receipt workflow.

**PUR-003 — Purchase receipt produces traceable Inventory effects.**
Valid product-linked Purchase receipt creates traceable Inventory movements and FIFO cost layers using the Purchase cost information.

**PUR-004 — A Purchase cannot be applied to Inventory twice.**
Duplicate Inventory application from the same Purchase is prevented.

**PUR-005 — Purchase/AP critical transitions are atomic where required.**
Operations that coordinate multiple dependent Purchase, payment, Accounts Payable, or Inventory changes must succeed or fail consistently when partial completion would corrupt business state.


## EDOC rules

**EDOC-001 — Purchase and Electronic Document are different concepts.**
A `Purchase` is an operational business record.

An `ElectronicDocument` is a received fiscal document.

Receiving, accepting, or classifying an Electronic Document does not automatically create a Purchase.

**EDOC-002 — Electronic Documents do not automatically modify Inventory.**
Inventory effects must be produced by explicit operational workflows rather than merely by importing or accepting fiscal XML.

**EDOC-003 — Received XML is quarantined before canonical acceptance.**
XML received manually or through Gmail enters the received-document staging/quarantine workflow before becoming a canonical Electronic Document.

**EDOC-004 — Duplicate fiscal documents are not independent economic facts.**
A duplicate fiscal document must not be persisted as a second accepted business event.

Duplicate detection is part of the received-document ingestion boundary.

**EDOC-005 — Hacienda document recognition and business processing are separate.**
A Hacienda XML 4.4 document family may be recognized and structurally valid even when Revestik does not currently enable business processing for that family.

Recognized-but-not-enabled documents must not be mislabeled as malformed XML.

**EDOC-006 — Secure XML validation uses local schemas.**
Received fiscal XML is validated using the implemented local Hacienda XSD platform.

DTD processing and unsafe external resource resolution are not allowed.

Schemas are not downloaded dynamically at runtime.

**EDOC-007 — `FechaEmision` is the economic date.**
The economic period of a received Electronic Document is determined by its `FechaEmision`.

Import time, Gmail synchronization time, quarantine time, and manual acceptance time do not replace `FechaEmision` for historical period reporting.

**EDOC-008 — History defaults to the current calendar month.**
Opening Received Documents History defaults `DateFrom` to the first day and `DateTo` to the last day of the current calendar month.

Clearing History filters returns to this current-month period.

**EDOC-009 — Historical date ranges are supported.**
Users may explicitly select another valid `DateFrom` / `DateTo` range for Received Documents History.

**EDOC-010 — Invalid historical date ranges are rejected.**
A date range where `DateFrom > DateTo` is invalid.

The backend validates the requested period.

**EDOC-011 — Pending review remains global.**
The Pending received-document queue is not restricted to the current History month.

Older documents that still require review remain visible while Pending.

**EDOC-012 — Period summaries follow the selected economic period.**
Received-document period summaries use the selected `FechaEmision` date range.

The period summary is intentionally not narrowed by free-text search, processing-status filtering, or accounting-category filtering applied to the History list.

**EDOC-013 — Accounting classification dimensions remain separate.**
CAByS, accounting category, accounting nature, operational destination, and payment condition are separate business concepts.

Automated suggestions remain reviewable and editable.

**EDOC-014 — Line-level classification may override document-level classification.**
When line-level overrides exist, the implemented classification and summary behavior respects the line-specific allocation instead of blindly treating the entire document as one category/destination.


## GMAIL rules

**GMAIL-001 — Gmail is a transport mechanism only.**
Gmail provides an external message/attachment transport path into the received-document workflow.

It does not directly create Purchases or Inventory movements.

**GMAIL-002 — Gmail access is read-only.**
The current integration uses the `gmail.readonly` OAuth scope.

**GMAIL-003 — Gmail-derived XML uses the same validation/quarantine boundary.**
XML retrieved through Gmail must pass the same recognition, validation, duplicate handling, and quarantine workflow as manual XML input.

**GMAIL-004 — Manual Gmail synchronization is single-flight.**
Overlapping synchronization runs are prevented.

**GMAIL-005 — Duplicate and rejected attachments are tracked.**
Repeated mailbox discovery must not create duplicate accepted fiscal documents.

Rejected attachments may use the implemented controlled retry behavior.

**GMAIL-006 — Gmail synchronization is manual.**
The current Gmail integrations synchronize only on explicit user request.

Background periodic synchronization is intentionally deferred. Manual synchronization
must preserve read-only access, duplicate safety, retry behavior, and single-flight
protection.

**GMAIL-007 — Bank-voucher Gmail sync must remain retryable.**
The voucher integration filters the mailbox to the configured sender and subject,
uses Gmail message id as its duplicate identity, and does not advance the last
successful synchronization cursor when a run contains per-message failures.

Persistent Gmail rate-limit errors stop the synchronization rather than producing
hundreds of independent failed-message results.

## Projects — approved PRJ-001–PRJ-037 baseline

These are original approved requirements, not proof that each detail is implemented. Compare against the current code before modifying workflows.

- **PRJ-001** — Projects represents a dossier for works/services supplied to a construction-materials customer: houses, kitchen furniture, renovations, finishes, supplies, sometimes installation or freight. Revestik mainly supplies and coordinates materials, rather than operating an entire construction business. (1,6,7)
- **PRJ-002** — A project may be registered before an accepted quotation or contract; can exist with no quotation, sale or contract, and may be created retrospectively. (2,3,8)
- **PRJ-003** — A Customer may have multiple simultaneously active Projects. Each Project belongs to **exactly one existing Customer**; additional contacts do not become co-owner Customers. (4,5,92)
- **PRJ-004** — Projects is an independent module that selects existing Customers. Customer master data is edited in Customers and reflected in Projects. (9,16,67,68)
- **PRJ-005** — Projects have a free-form name, not a visible mandatory code. The same Customer cannot have two projects with the same name; show a user-friendly duplicate message. Names like 'Casa 1'/'Casa 2' differ. (10,11, final observation)
- **PRJ-006** — Project-specific address optional and should reuse the established Costa Rican structured-location approach; estimated start/end dates optional. (12,13,18)
- **PRJ-007** — One or multiple Project-specific contacts permitted, with their role/contact details. (14,15)
- **PRJ-008** — No mandatory project-type classification. (17)
- **PRJ-009** — States: Planning, PendingApproval, Active, Paused, Completed, Cancelled, Archived; state changes are manual, attributed to a user and date. (19–21)
- **PRJ-010** — Completed means agreed work fulfilled; a completed Project may reopen and receive new warranty/follow-up records. Paused means temporary suspension. Archived means retained without current activity, including projects the client indefinitely postpones; cancellation is distinct. (22–24,87,88,97)
- **PRJ-011** — Project can be permanently deleted along with **its own** files/events/records; never delete its Customer or independent sales/quotations/accounting records. Deactivation of Customer must not automatically erase its dossier. (25,26,93)
- **PRJ-012** — One primary responsible user per Project. **Only responsible user edits**, Administrator may intervene. Creation, visibility, reassignment and read-only access matrix still need precise definition. (76,77,78,96)
- **PRJ-013** — Significant actions (create, edit, status changes, void, download, relevant sensitive access) should support an administrative audit history. (33–35,80)
- **PRJ-014** — Timeline sorted newest-first, manually added events with title, description, actual event date, type, comments, and multiple attachments. Backdated events allowed. (27,28,31,36)
- **PRJ-015** — Event categories are administrator-configurable: advances, meetings, agreements, scope changes, payments, incidents, deliveries etc. (29,30)
- **PRJ-016** — User-facing event date is the **actual date of occurrence**, not a second visible date. Technical recorded/modified timestamps may exist for audits. Show creator and modifier. (32,33)
- **PRJ-017** — Corrections preserve previous values through auditing. Events can be voided without deleting their supporting history/evidence. Users can append comments without overwriting the original entry. (34,35,37)
- **PRJ-018** — **No automatic entries from Quotations, Sales or other modules.** Events and commercial PDF uploads are manually recorded. Filters: category, date, user and whether attachments exist. (38,39,69–72)
- **PRJ-019** — Internal image, PDF, Word and Excel uploads; images should be resized/compressed to reduce hosting/storage cost. Plan captures/screenshots are allowed, including SketchUp screenshots, but **no editable SketchUp documents or videos**. Avoid heavyweight files. (40, final observation)
- **PRJ-020** — Allow linking files to general Project dossier and/or one or multiple events; categorize contracts, plans, photos, receipts, deliveries, other. (42,43,75)
- **PRJ-021** — In-app image/PDF preview; photo gallery and before/after comparisons. Preserve versions when a document is replaced. (44–46)
- **PRJ-022** — Users may permanently remove files. Access is private/internal with authorized download; no public sharing or customer portal. (47,50,81)
- **PRJ-023** — No requirement for advanced per-file metadata, full-text searching, or file approval/rejection workflows. (48,49,51)
- **PRJ-024** — Maximum upload size to be recommended/validated during technical PLAN; no number approved yet. (41)
- **PRJ-025** — Agreement is a normal timeline event, with manually recorded acceptance (who, when, medium) and state Pending/Fulfilled/Modified/Unfulfilled. (52–54)
- **PRJ-026** — Manual changes of scope, project incidents, evidence, responsible party and resolution must be documented. No separate formal client-approval workflow. (55,56,58)
- **PRJ-027** — Agreements/incidents/tasks may have due dates. Upcoming/overdue alerts appear in the existing Dashboard; future activities can have owners. (57,65,66,85)
- **PRJ-028** — All Projects can run in a simple way without mandatory stages. When stages are used, they may include status, owner, dates and documents; reusable stage templates undecided. (59–62)
- **PRJ-029** — Visible progress bar automatically changes according to **predefined event/milestone percentages**, not arbitrary counts or image uploads. Closing the project may complete 100%. Exact milestones, weights and rollback/void rules remain to be decided. No example 5%/30%/45% distribution is approved. (59,63,64,94)
- **PRJ-030** — Users manually download quotations/sales PDF from their existing modules and upload them into Projects. Multiple quote/sale documents possible; no automatic source linkage or conversion propagation. (69–73)
- **PRJ-031** — Users can record the total amount agreed manually and register individual payments/abonos with real payment date and uploaded payment evidence; abonos reduce the displayed remaining balance. A receipt can evidence several events. (73–75,91,95)
- **PRJ-032** — Project amounts/payments are **manual operational tracking**, separate from authoritative Sales payments or fiscal accounting. Creating a Project payment must not mark Sale as paid, add accounting entries or alter inventory. (71–75,91)
- **PRJ-033** — Currency, overpayment, corrections/voids and changes to agreed amount require final design decisions before financial implementation.
- **PRJ-034** — Modules workflow: Projects → select Customer → select Project → tabs: Summary, Activity, Documents, Agreements, Payment Receipts, Plans. Summary + activity accessible naturally; search by Customer name; responsive for field-photo uploads. (82–86)
- **PRJ-035** — Formal close with date, observation/evidence and later follow-up entries. No client login. (87,88,81)
- **PRJ-036** — Lightweight downloadable Project report PDF is desired if reasonable effort/resource usage; should not embed all heavyweight files by default. (89)
- **PRJ-037** — Full discussed functional scope is desired, but delivery is approved in incremental verified blocks, not one giant change. (90 and subsequent approval)

> Historical clarification: PRJ-033 records an initial
> design question. B05 subsequently established CRC/USD
> currency restrictions, overpayment prevention, audited
> corrections and logical voids. These are no longer
> outstanding design decisions.
## Projects — subsequent owner-approved decisions

These decisions supplement the PRJ baseline and are preserved separately from historical implementation notes.

1. New Project starts at `Planning`.
2. Authenticated creator automatically becomes primary responsible user.
3. Only Administrator can reassign the responsible user.
4. Authorized roles can view other responsible users' Projects; only responsible user or Administrator can edit.
5. Agreed amount/budget is optional on creation and can change later.
6. Existing Projects remain readable under an inactive Customer; no new Projects may be created for inactive Customers.

## Current safeguards to verify against implementation

- Completed, Cancelled and Archived Projects reject protected financial and payment-evidence writes, including for Administrator.
- Project abonos are independent of SalePayments, bank postings, inventory and fiscal XML; CRC/USD are not automatically converted.
- Milestone weights must total 100% for plan activation; progress does not automatically formally close a Project.
- Project attachments are private and project-scoped. Unlinking a payment evidence document does not delete its source file.
- The source code, migrations and tests are definitive evidence for implemented behavior. This document does not certify untested capabilities.

## Approved requirements and implementation status (2026-11-26)

SQL remains the authoritative source for public visibility and pricing; the proposed separate persistent publication mechanism is cancelled. Expired pending uploads may be removed automatically. Active orphan media requires explicit administrator confirmation and reference revalidation. Preserve explicit owner-associated media lifecycle and visibility rules. See [final closure plan](REVESTIK-FINAL-CLOSURE-PLAN.md).

**Acceptance update — 2026-12-08:** The existing pending-media cleanup and administrator-confirmed active orphan maintenance are retained; see [OPERATIONS.md](OPERATIONS.md) and the [FINAL-UX-10 release record](FINAL-UX-10-RELEASE-READINESS.md). This is a status update, not a new business rule or authorization to remove files. The earlier PUB rules retain their original scope and provenance. Public cart ownership and server-authoritative quantities, price breakdown and proforma behavior remain unchanged; the local cart key migration preserves the same logical identity. The Solutions expansion adds two editorial application keys, not private inventory or fiscal behavior. Production acceptance remains separate.
