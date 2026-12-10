# Revestik

## Enterprise Management & Digital Commerce Platform

Revestik is a .NET 10 modular monolith built for a Costa Rican construction materials and architectural finishes business. It brings internal commercial and operational workflows together with a multilingual, customer-facing digital platform—while keeping business rules, permissions, and sensitive data under server-side control.

[Official website](https://revestikcr.com) · [GitHub repository](https://github.com/cristoferlee/revestik)

[![.NET 10](https://img.shields.io/badge/.NET-10.0-512BD4?logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/)
[![EF Core 10.0.10](https://img.shields.io/badge/EF%20Core-10.0.10-512BD4?logo=dotnet&logoColor=white)](https://learn.microsoft.com/ef/core/)
[![SQL Server](https://img.shields.io/badge/Database-SQL%20Server-CC2927?logo=microsoftsqlserver&logoColor=white)](https://www.microsoft.com/sql-server)
[![Azure](https://img.shields.io/badge/Cloud-Microsoft%20Azure-0078D4?logo=microsoftazure&logoColor=white)](https://azure.microsoft.com/)
[![CI](https://github.com/cristoferlee/revestik/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/cristoferlee/revestik/actions/workflows/ci.yml)

## Project overview

Construction materials and architectural finishes businesses coordinate customers, quotations, sales, stock, purchasing, suppliers, projects, and supporting documents. Revestik was created to bring these connected workflows into one business system while also providing a polished digital channel for product discovery and project presentation.

The internal platform and public website share one authoritative application host, but not one data-access policy: private operational records remain protected, and public catalog content is managed separately from internal inventory.

## Enterprise management capabilities

| Area | Verified capabilities |
| --- | --- |
| Customers and commercial workflows | Customer records, quotations, sales, discounts, partial payments, and downloadable PDF documents |
| Inventory | Stock movements, physical counts, FIFO cost layers, and traceable cost provenance |
| Purchasing | Supplier and purchase records, accounts payable workflows, and explicit inventory receiving |
| Fiscal documents | Intake, validation, classification, and reconciliation of supported Costa Rican electronic fiscal documents, including supported Hacienda XML 4.4 documents. This is an incoming-document workflow: Revestik does not issue, sign, or submit Costa Rican electronic invoices. |
| Finance and reporting | Expense and bank-voucher records, review workflows, and operational summaries such as gross margin and operating results |
| Projects | Customer-linked project records, tasks, milestones, activity, private documents, and separate operational payment tracking |
| Documents | Server-generated PDFs for commercial and other supported workflows |
| Integrations | Read-only/manual Gmail intake workflows for received documents and vouchers; BCCR exchange-rate data |
| Administration | ASP.NET Core Identity, Google OAuth, role- and policy-based authorization, and security audit records |

These modules retain important domain boundaries. For example, receiving fiscal XML does not itself receive inventory; project payment tracking is separate from sales payments and accounting; and Gmail voucher processing is not automatic bank reconciliation or payment posting.

## Customer-facing platform

The public website complements business operations with multilingual content and product discovery:

- Spanish, English, and German public experiences.
- A public product catalog with its own records, separate from internal inventory products.
- An architectural project portfolio with photography galleries, interactive material hotspots, and links to eligible catalog materials.
- A shopping cart and preliminary quotation/inquiry workflow; it is not an online checkout marketplace.
- Administrator-only inline editing on the public site, protected by server-side authentication and authorization.
- Responsive layouts for desktop and mobile experiences.
- Server-enforced public visibility, with private customer, project, inventory-cost, and financial data kept outside public responses.
- A locally verified, configuration-gated commercial SEO candidate: multilingual canonical and hreflang metadata, public image eligibility, and on-demand XML sitemap discovery. This candidate has not been deployed or commercially enabled.

## System architecture

Revestik is a **.NET 10 modular monolith**, not a microservices system. `Revestik.Api` is the unified, authoritative ASP.NET Core host for the administrative client, public website, APIs, business services, persistence, and integrations.

```mermaid
flowchart LR
    browser["Staff and customers<br/>Web browser"]

    subgraph aca["Azure Container Apps — unified application deployment"]
        api["Revestik.Api<br/>ASP.NET Core 10 authoritative host"]
        client["Revestik.Client<br/>Blazor WebAssembly administration<br/>/administracion"]
        public["Revestik.Public<br/>SSR Razor Components<br/>interactive server-side editing"]
        identity["ASP.NET Core Identity<br/>roles and authorization"]
        ef["Entity Framework Core"]
        api --> identity
        api --> ef
        api -->|hosts| client
        api -->|hosts| public
    end

    shared["Revestik.Shared<br/>transport contracts and DTOs"]
    browser --> client
    browser --> public
    client -. contracts .-> shared
    public -. contracts .-> shared
    api -. contracts .-> shared
    identity --> oauth["Google OAuth"]
    ef --> sql[("Azure SQL Database<br/>SQL Server")]
    api --> storage["Durable storage<br/>private documents and public media"]
    api --> integrations["External integrations<br/>Gmail · BCCR · Hacienda-related workflows"]
```

| Project | Responsibility |
| --- | --- |
| `Revestik.Api` | Unified ASP.NET Core host, Minimal APIs, Identity and authorization, business rules, EF Core, storage, integrations, and hosted web applications |
| `Revestik.Client` | Authenticated administrative interface built with Blazor WebAssembly |
| `Revestik.Public` | Public Razor Components website with server-side rendering and interactive server components for authorized editing |
| `Revestik.Shared` | Shared request/response contracts and DTOs; not a persistence or authorization layer |

## Technology stack

| Responsibility | Technologies |
| --- | --- |
| Application runtime and APIs | .NET 10, ASP.NET Core 10, Minimal APIs |
| Administrative experience | Blazor WebAssembly on .NET 10 |
| Public experience | ASP.NET Core Razor Components, server-side rendering, interactive server components |
| Persistence | Entity Framework Core 10.0.10, SQL Server, Azure SQL Database, EF Core migrations |
| Identity and access | ASP.NET Core Identity, Google OAuth, server-side roles and policies, antiforgery protection |
| Document generation | QuestPDF |
| Integrations | Gmail, BCCR exchange-rate data, and Costa Rican fiscal-document workflows |
| Hosting and durable data | Azure Container Apps, Azure SQL Database, durable file storage, Docker |
| Quality and automation | xUnit, SQL Server Testcontainers, GitHub Actions |

## Engineering and quality assurance

- **Server-authoritative business rules:** Browser validation improves usability; trusted authorization, calculations, and state transitions are enforced by the API.
- **Security boundaries:** Role and resource checks, antiforgery protection for applicable mutations, private file access, and public/private data separation.
- **Transactional integrity:** Related updates are coordinated so business operations do not leave partial state.
- **FIFO cost provenance:** Inventory consumption and reversal preserve traceable cost-layer history.
- **SQL Server integration testing:** xUnit tests use SQL Server through Testcontainers where SQL Server behavior matters.
- **Continuous integration:** The GitHub Actions CI workflow restores, builds, tests, publishes the unified host, and checks hosted Blazor assets. A separate manually triggered workflow builds a container image; the repository workflows do not themselves establish that a revision is deployed to Azure.
- **Containerized delivery:** Docker packaging targets the .NET 10 ASP.NET runtime.
- **Architecture records:** Accepted ADRs document decisions and their historical context; the current architecture documentation describes the implemented four-project topology.
- **Controlled release verification:** Local test results, CI, an Azure deployment, public availability, and commercial launch approval are treated as distinct evidence.
- **Cloud resource evaluation:** Azure capacity and cost decisions are documented and evidence-based; historical optimization work did not authorize a new capacity change.

**Owner-reported local regression evidence:** The December 8, 2026 FINAL-UX-10D release-candidate run passed 1,718 of 1,718 xUnit tests and 9 of 9 JavaScript scenarios. This was the local release-candidate regression, not a full regression run against the subsequent production hotfix commit. The separate focused hotfix verification reported 76 of 76 tests passed; that focused result does not represent a full-suite run.

**Latest local SEO candidate evidence (December 10, 2026):** SEO-02E passed **1,859 of 1,859 xUnit tests**, with zero failed or skipped tests, in 15 minutes 13 seconds. The 14-file source/test manifest was verified before and after the run. SQL integration reused one container and one migrated disposable template across 93 restores and cleanups. This is local evidence for the SEO candidate, not production verification or a new JavaScript run. See the [SEO-02 acceptance record](docs/SEO-02-LOCAL-ACCEPTANCE.md).

## Production deployment and release status

Revestik is deployed to production with a publicly accessible customer-facing website. The following results are **owner-reported verification from December 8, 2026, Costa Rica local time**; they are dated evidence, not checks executed during this README update or a statement of current live health.

| Status | Evidence and limits |
| --- | --- |
| Implemented | Enterprise workflows and the public platform are present in the repository. The public redesign was locally accepted through FINAL-UX-10D. |
| Deployed and publicly accessible | The active production revision was reported healthy, running at maximum scale, and receiving 100% of traffic. This confirms the reported deployment and public reachability at the verification time only. |
| Production database | 60 of 60 migrations were reported applied. The legal hotfix introduced no additional SQL schema changes. |
| Focused hotfix verification | 76 of 76 focused legal-hotfix tests passed. Four legal document routes returned HTTP 200; legal pages retained `noindex`; the footer presented four legal links in each of Spanish, English, and German (12 of 12 verified). |
| Release-candidate regression | The separate local run passed 1,718 of 1,718 xUnit tests and 9 of 9 JavaScript scenarios. The evidence does not establish that the full regression suite ran against the final hotfix commit. |
| Public account registration | Registration remained restricted at the time of verification; this is not evidence that public registration is available. |
| Commercial launch | The verification does not establish formal commercial launch approval. Public reachability and a healthy deployment are separate from that decision. |
| Search indexing | Legal pages retained `noindex`. SEO-02 is locally verified, but deployment and commercial indexing activation have not been approved or performed in this work. |

These results do not establish current infrastructure health beyond the dated verification, public-registration availability, independent penetration testing, disaster-recovery readiness, or guaranteed uptime. Do not infer those conditions from the reported checks, local test results, or CI.

The project does not claim guaranteed availability, independent security certification, or fully audited disaster recovery.

## Development and delivery journey

Revestik is a real-world engineering initiative spanning business requirements analysis, system design, full-stack implementation, domain and data modeling, automated testing, performance and resource evaluation, cloud infrastructure, and production verification. The repository records both technical decisions and the evidence boundaries that remain between a working local candidate and an approved production release.

## Local development

The standard integrated workflow starts **`Revestik.Api` alone**. It hosts the administrative Blazor WebAssembly application and the public website.

### Prerequisites

- .NET 10 SDK.
- SQL Server for local application data.
- Docker Desktop/WSL2 or an equivalent Docker environment for Testcontainers-backed integration tests.
- Local OAuth or integration configuration only for the features being exercised. Keep credentials in user secrets or another approved local secret store; never commit them.

### Restore and run

From the repository root in PowerShell:

```powershell
dotnet restore Revestik.sln
dotnet run --project .\src\Revestik.Api\Revestik.Api.csproj --launch-profile https
```

The checked-in HTTPS profile uses `https://localhost:7126`. Configure the local database and any required integration settings separately; do not copy private configuration into source control.

### Run tests

```powershell
dotnet test .\tests\Revestik.Api.Tests\Revestik.Api.Tests.csproj
```

Some integration tests require Docker and SQL Server Testcontainers. See [DEVELOPMENT.md](docs/DEVELOPMENT.md) for the current setup, configuration, and verification guidance.

## Technical documentation

- [Architecture](docs/ARCHITECTURE.md)
- [Business rules and invariants](docs/BUSINESS_RULES.md)
- [Security model](docs/SECURITY.md)
- [Development and testing](docs/DEVELOPMENT.md)
- [Deployment and operations](docs/OPERATIONS.md)
- [Roadmap and delivery status](docs/ROADMAP.md)
- [Architectural decision records](docs/adr/)
  - [ADR-001: Architecture](docs/adr/001-architecture.md) — original project layout; historical context for the current four-project architecture.
  - [ADR-002: Authentication](docs/adr/002-authentication.md)
  - [ADR-003: Database](docs/adr/003-database.md)
  - [ADR-004: Public content publication](docs/adr/004-publication-architecture.md)
  - [ADR-005: Hosting and CDN](docs/adr/005-hosting-and-cdn.md)
  - [ADR-006: Container resource allocation](docs/adr/006-container-resource-allocation.md)
- [SEO-02 commercial indexing — local acceptance, metrics, source manifest and release gates](docs/SEO-02-LOCAL-ACCEPTANCE.md)
- [FINAL-UX-10 release readiness — local acceptance and outstanding production gates](docs/FINAL-UX-10-RELEASE-READINESS.md)
- [Azure production and cost checkpoint — historical, November 26, 2026](docs/AZURE-COST-OPTIMIZATION-CHECKPOINT-20261126.md)
- [Repository contribution and approval workflow](AGENTS.md)

Historical checkpoints and ADRs record evidence and decisions at the time they were written; consult current source and the latest dated release record for current implementation status.

## About the developer

I am a self-taught software engineering professional transitioning into technology after extensive experience in business management. Revestik brings that operational perspective together with hands-on business analysis, full-stack development, software architecture, testing, and cloud engineering.

## Special acknowledgments

Thank you to **Microsoft**, **Microsoft Azure**, **GitHub**, **GitHub Copilot**, **OpenAI and ChatGPT**, **Coursera**, and the **.NET and broader open-source communities**. Their educational resources, documentation, cloud infrastructure, development tools, and AI-assisted engineering capabilities have supported learning and the development of this project. These acknowledgments do not imply sponsorship, partnership, or endorsement.
