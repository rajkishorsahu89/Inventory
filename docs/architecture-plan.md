# ERP Product — Architecture & Module Plan

Status: draft v1 (2026-09-09)
Owner: rajkishor.sahu.one@gmail.com

This document consolidates the product/architecture planning discussion into a single
structured reference. It covers module taxonomy, the composable-SaaS entitlement model,
data model sketches, and the target solution structure.

---

## 1. Guiding principle

> One ERP Platform + independently purchasable business modules + explicit dependencies
> + feature-level entitlements.

Do not build "one app where every tenant gets everything." A tenant can buy HRMS only,
Finance only, or the full suite — the platform core is always present; business modules
are switched on per tenant.

---

## 2. HRMS module taxonomy

Top-level, kept flat enough that each branch can become its own bounded context:

```
HRMS
├── Employee
├── Attendance
├── Leave
├── Payroll
├── Tax
├── Benefits & Retirement
└── Employee Self Service (ESS)
```

Payroll and Benefits are deliberately **separate bounded contexts**, not one mega-module.
Payroll *consumes* Benefits/Retirement configuration rather than owning it.

### 2.1 Payroll data flow

```
Employee
   ↓
Salary Structure
   ↓
Attendance + Leave
   ↓
Payroll Engine
   ↓
Benefits & Retirement (EPF, EPS, ESI, NPS, Gratuity, Other)
   ↓
Tax Engine
   ↓
Deductions
   ↓
Net Salary
   ↓
Payslip
   ↓
Finance / GL
```

### 2.2 Benefits & Statutory Compliance

A dedicated capability under HRMS (not inside Payroll) so PF/EPF, EPS, ESI, NPS,
gratuity, insurance, pension and future country-specific statutory benefits have room
to grow without bloating Payroll itself.

### 2.3 EPF/PF data model (India) — pattern to generalize

Model statutory rules as **configurable, effective-dated data**, not hard-coded
percentages in payroll code — statutory rates change periodically.

```
EmployeePFProfile
├── EmployeeId
├── UAN
├── PFApplicable
├── PensionApplicable
├── VoluntaryPF
├── EffectiveFrom
└── EffectiveTo

PFContribution
├── PayrollId
├── EmployeeId
├── EmployeeContribution
├── EmployerContribution
├── PensionContribution
├── PFWage
└── ContributionPeriod
```

**Resolved:** v1 scope is explicitly India-only for calculation logic (PF/EPS/ESI/PT/TDS
stay India-specific Domain services) — building a full multi-country rule engine now
would be premature abstraction with zero non-India customers to validate it against.
Compromise to avoid a later rewrite: add a `Country` column to every statutory table
now, so `EmployeePFProfile`/`PFContribution` become the India instance of a
`StatutoryRuleSet`-shaped pattern (`Country='IN'`, `RuleType`, `EffectiveFrom/To`,
`ConfigJson`) without building the second country's logic until it's an actual
requirement.

### 2.4 Finance integration mapping

| Capability | Primary module | Finance integration |
|---|---|---|
| EPF/PF | HRMS → Payroll/Benefits | Yes |
| EPS | HRMS → Benefits | Yes |
| NPS | HRMS → Benefits | Yes |
| Gratuity | HRMS → Benefits | Yes |
| ESI | HRMS → Payroll/Statutory | Yes |
| Professional Tax | HRMS → Payroll/Tax | Yes |
| TDS | HRMS → Payroll/Tax | Yes |
| Salary | HRMS → Payroll | Yes |
| Employee Expense | Expense Management | Yes |
| Fixed Asset | Asset Management | Yes |

Payroll produces accounting entries that Finance consumes, but never owns Finance's
tables directly:

```
Payroll
   ├── Employee Salary
   ├── Employee PF Deduction
   ├── Employer PF Contribution
   ├── Tax Deduction
   └── Other Contributions
          ↓
       Finance → Journal Entry
```

### 2.5 Shared domains reused across modules

Some domains serve two masters — model once, expose two views:

- **Asset**: HRMS → Employee Asset Assignment; Finance → Fixed Asset Accounting
  (depreciation, disposal, transfer) — same underlying `Asset` domain.
- **Expense**: usable with HRMS + Expense alone (simplified reimbursement/external
  accounting integration) or fully wired to Finance (AP → Payment → GL) when Finance
  is enabled on the tenant.

---

## 3. Composable SaaS / entitlement model

```
                         ERP SaaS
                            │
              ┌─────────────┴─────────────┐
              │       PLATFORM CORE        │
              │  Organisation / Tenant     │
              │  Identity / SSO            │
              │  Users / Roles / Permissions│
              │  Subscription              │
              │  Module Entitlements       │
              │  Workflow                  │
              │  Notifications             │
              │  DMS                       │
              │  Audit                     │
              │  API Gateway               │
              └─────────────┬─────────────┘
                            │
       ┌────────────┬───────┼────────┬─────────────┐
      HRMS       Finance    GST     CRM       Inventory
       │            │       │        │             │
    Payroll      Accounting │      Sales       Warehouse
       │                    │
   Benefits              E-Invoice
   EPF/PF                E-Way Bill
```

### 3.1 Module dependency engine

Dependencies are explicit, not implicit:

```
Payroll     → requires HRMS
Benefits    → requires Payroll
EPF/PF      → requires Payroll
GST         → requires Finance
E-Invoice   → requires GST, Finance
Warehouse   → requires Inventory
Manufacturing → requires Inventory, Warehouse
```

Two ways to handle a dependent purchase (e.g. tenant buys Manufacturing):

- **Option A — auto-include**: activating Manufacturing silently activates Inventory +
  Warehouse.
- **Option B — dependency pricing**: show Inventory + Warehouse as required line items
  before checkout.

Recommendation carried over from the discussion: **Option B commercially, Option A
technically** — show the dependency cost to the buyer, but activation itself is
automatic once purchased.

### 3.2 Core entitlement tables

```
Modules
────────────────────
Id, Code, Name, Description, ModuleType, IsCore, IsActive, DisplayOrder, Version, CreatedDate

ModuleDependencies
────────────────────
Id, ModuleId, RequiredModuleId, DependencyType, IsMandatory

OrganisationSubscriptions
────────────────────
Id, OrganisationId, PlanId, StartDate, EndDate, Status, AutoRenew

OrganisationModules
────────────────────
Id, OrganisationId, ModuleId, Status, ActivatedDate, ExpiryDate, PlanId
```

**Resolved — feature/permission entitlement schema** (closes the gap between the
narrative in §3.3 and the actual tables the authorization middleware in §3.4 needs to
query):

```
Features
────────────────────
Id, ModuleId, Code, Name

Permissions
────────────────────
Id, FeatureId, Code (e.g. "Payroll.Run"), Name

Roles
────────────────────
Id, OrganisationId (null = system role), Name, IsSystemRole

RolePermissions
────────────────────
RoleId, PermissionId

UserRoles
────────────────────
UserId, RoleId, OrganisationId

OrganisationFeatureOverrides
────────────────────
OrganisationId, FeatureId, IsEnabled
```

This is what turns "HRMS Basic vs Professional vs Enterprise" (§3.5) from a sales
concept into something the API can actually enforce: a plan grants a set of
`Features`; `OrganisationFeatureOverrides` allows exceptions per tenant without a new
plan; `RolePermissions`/`UserRoles` layer per-user access on top within whatever the
tenant's plan allows.

Example `Modules` seed set (note: **ESS was missing from the original master-table
example despite appearing in every top-level module list — add it**):

```
PLATFORM, HRMS, PAYROLL, BENEFITS, TAX, ESS, FINANCE, GST, EINVOICE, EWAYBILL,
CRM, SALES, PROCUREMENT, INVENTORY, WAREHOUSE, MANUFACTURING, EXPENSE, ASSET, PROJECT
```

### 3.3 Module → Feature → Permission

Entitlement should not stop at module level:

```
HRMS
├── Employee Management → Employee List, Create, Edit, Delete
├── Attendance → Web, Face, Biometric, GPS
├── Payroll → Salary, Payroll Run, Payslip, Tax
└── Benefits → PF/EPF, ESI, NPS, Gratuity
```

This is what makes tiered plans possible (HRMS Basic / Professional / Enterprise —
see §3.5).

### 3.4 Enforcement — server-side, not UI-only

Never rely on `if (moduleEnabled) showMenu()` for security; the Angular check is UX
only. Every API request must re-check entitlement:

```
Request → Authentication → Organisation → User → Role/Permission
        → Module Entitlement → Business Authorization → API
```

If the module isn't entitled: `403 Forbidden`, regardless of what the UI shows.

### 3.5 Example subscription tiers & pricing (draft — needs market validation)

```
HRMS Basic:        Employee, Organisation, Leave, ESS
HRMS Professional: + Recruitment, Onboarding, Attendance, Performance
HRMS Enterprise:   + Payroll, Tax, PF/EPF, ESI, NPS, Face Attendance,
                    Biometric, AI HR Agent
```

Customers add modules incrementally (+Finance, +GST, +CRM, +Inventory,
+Manufacturing, +Expense, +Asset) without a tenant migration.

**Pricing model:** hybrid, matched to what actually drives cost/value per module —
**per-employee-per-month (PEPM)** for HR-suite modules (cost scales with headcount,
the standard model every HRMS competitor uses), **per-active-user-per-month** for
business-suite modules (only specific staff use Finance/CRM/Inventory, not the whole
headcount), and **flat tiers by transaction volume** for GST/Compliance (filing
volume is the real cost driver, not seats). No separate platform base fee — folded
into the tier price.

⚠️ **The figures below are a starting benchmark against Indian HRMS/ERP SaaS
competitors (Keka, greytHR, Zoho People), not finalized pricing** — validate against
actual infrastructure cost and real customer willingness-to-pay before launch.

**HRMS tiers:**

| Tier | Modules | Price | Minimum |
|---|---|---|---|
| Basic | Employee, Org, Leave, ESS | ₹49/employee/mo | ₹999/mo |
| Professional | + Recruitment, Onboarding, Attendance, Performance | ₹99/employee/mo | ₹1,999/mo |
| Enterprise | + Payroll, Tax, PF/EPF, ESI, NPS, Face Attendance, Biometric, AI HR Agent | ₹179/employee/mo | ₹3,499/mo |

The per-tier minimum matters for small accounts — a 10-employee company shouldn't
generate a ₹490/month invoice, it isn't worth the support cost.

**Business module add-ons** (ship in Phase 3+, per §9):

| Module | Price | Minimum |
|---|---|---|
| Finance (GL/AP/AR) | ₹299/user/mo | ₹1,499/mo |
| GST + E-Invoice + E-Way Bill | ₹499/mo (≤1,000 txns), ₹1,499/mo (unlimited) | flat |
| CRM + Sales | ₹249/user/mo | ₹999/mo |
| Inventory + Warehouse | ₹349/user/mo | ₹1,499/mo |
| Manufacturing | ₹499/user/mo | ₹2,499/mo |
| Extensions (Asset + Expense + Project) | ₹149/user/mo | — |

**Annual discount:** ~17% off (2 months free) for annual prepay — standard SaaS lever
that also reduces payment-failure/dunning churn (§3.8) since it's charged once
instead of monthly.

**Implementation note:** this is where §3.1's dependency-pricing display (Option B —
show required-module cost at checkout) and §3.8's Razorpay proration gap become
concrete — a customer on HRMS Enterprise adding GST mid-cycle needs a prorated
invoice for the partial month, which `ERP.Platform.Subscription` must compute itself
since Razorpay doesn't handle proration natively.

### 3.6 GST boundary — resolved via event subscription, not a hard dependency

`GST → requires Finance` (§3.1) stays the only **hard** module dependency. Sales and
Procurement do **not** get a compile-time dependency on GST — instead they publish the
domain events already listed in §6.3 (`SalesOrderCreated`, `GoodsReceived`, …), and GST
*subscribes* to those events only when the GST module is enabled on the tenant. This
keeps the dependency graph in §3.1 accurate (Sales/Procurement work fine with GST
disabled) while still making the trigger explicit:

```
Sales/Purchase transaction → (event) → GST calculation (if GST enabled) → Finance (GL)
                                                                        → E-Invoice / E-Way Bill (if enabled)
```

### 3.7 Free trial (14 days)

Reuses the subscription/entitlement tables already defined above — a trial is a
`Status` on `OrganisationSubscriptions`, not a separate system.

```
Signup (email or SSO) → Organisation created → OrganisationSubscription
    { PlanId = selected plan, Status = Trial, TrialEndsAt = Now + 14d }
    → OrganisationModules activated for that plan's modules
    → signing-up user becomes Organisation Admin
    → no payment method required
```

`OrganisationSubscriptions` gains:

```
Status          — Trial | Active | Expired | Cancelled | PastDue
TrialEndsAt     — nullable; set only when Status = Trial
ConvertedAt     — nullable; set when a trial converts to a paid plan
```

**Expiry — a background job, not a request-time check.** A daily
`TrialExpiryWorker` (added to `ERP.Workers`, §6) finds subscriptions where
`Status = Trial` and `TrialEndsAt <= Now`:
- No conversion → `Status → Expired`, corresponding `OrganisationModules` deactivated.
  This means §3.4's enforcement chain needs no trial-specific logic — expired trial
  and lapsed paid subscription hit the exact same `403` path.
- Data is never deleted on expiry, only access revoked — converting later restores
  access immediately with nothing to migrate.
- Notifications at day 7, day 13, and day 14 (via `ERP.Platform.Notification`, §6.9) —
  reuses the same event-driven notification path as everything else, no new channel.

**Abuse prevention (light-touch for v1):** block a second trial from the same email
domain within a cooldown window (e.g. 90 days) at signup — a simple existence check
against `Organisations`, not a dedicated fraud system.

**Scope note:** the trial should activate the *specific plan the visitor selected*
(e.g. HRMS Enterprise), not the entire platform — keeps the trial honest about what
they're evaluating and consistent with §3.5's tiered plans, rather than a separate
"everything unlocked" mode to maintain.

This belongs in **Phase 1** (§9) — self-serve signup is part of the Foundation phase's
Subscription/Entitlement work, not a later add-on.

### 3.8 Payment gateway — Razorpay (merchant entity is India-registered)

**Decision:** Razorpay, not Stripe. This is a hard eligibility constraint, not a
feature preference — Stripe paused onboarding new India-domiciled merchants in 2022
(RBI-related regulatory reasons), so it may not be usable as the primary gateway for
an India-registered company regardless of feature comparison. Even where available,
Stripe in India is effectively cards-only, while the target customer (Indian SMBs —
the same audience the GST/PF/ESI modules are built for) overwhelmingly pays via
**UPI and Netbanking**. Razorpay is India-domiciled and supports UPI/Netbanking/cards/
EMI natively.

**Trade-off to plan for:** Razorpay Subscriptions is more basic than Stripe Billing —
it doesn't natively handle complex mid-cycle changes well (a tenant adding the GST
module partway through a billing cycle, per §3.1's dependency-pricing model). That
proration/mid-cycle-upgrade logic needs to be owned by `ERP.Platform.Subscription`
rather than delegated to the gateway.

**Not a lock-in:** the gateway sits behind an `IPaymentGateway` port in Infrastructure
— same pattern as `IPayrollRunRepository` (§6.2). Razorpay is the implementation now;
if an international entity is ever incorporated, Stripe becomes a second
implementation, not a rewrite.

**Trial-to-paid flow (extends §3.7):**

```
Day 14 (TrialEndsAt reached)
   │
   ├── Payment method on file? ──Yes──▶ Charge via Razorpay
   │                                    ├── Success → Status: Active, ConvertedAt set
   │                                    └── Failure → Status: PastDue, retry (dunning)
   │
   └── No payment method ──▶ Status: Expired, OrganisationModules deactivated
                              (same path as §3.7 — no special-casing)
```

Data model addition:

```
PaymentMethods   — Id, OrganisationId, Provider (RAZORPAY), Token, IsDefault
Invoices         — Id, OrganisationId, SubscriptionId, Amount, Status, IssuedDate, DueDate
Payments         — Id, InvoiceId, Provider, ProviderPaymentId, Amount, Status, PaidAt
WebhookEvents    — Id, Provider, EventType, Payload, ProcessedAt   (Razorpay webhooks
                    for payment success/failure/refund — processed idempotently)
```

`PastDue` (already in §3.7's `Status` enum) triggers a short dunning window — reuse
the day-7/day-13/day-14 notification pattern from §3.7 for failed-payment retries
rather than a separate flow.

---

## 4. Database strategy

**Engine: SQL Server** (EF Core's `Microsoft.EntityFrameworkCore.SqlServer` provider),
deliberately decoupled from a specific hosting model — Azure SQL Database, Azure SQL
Managed Instance, a VM, or on-prem SQL Server all work without a code change, so the
hosting decision can be made independently (and later) from the schema/EF Core work.

One database, logical schema per bounded context — not a DB per module, not DB per
tenant (initially):

```
platform, identity, organisation, hr, attendance, payroll, benefits, finance, tax,
gst, sales, crm, procurement, inventory, warehouse, manufacturing, asset, expense,
project, workflow, document, notification, audit, reporting
```

A tenant without Finance still has Finance tables in the DB — they simply can't reach
Finance functionality without the entitlement (enforced in §3.4).

**Resolved — multi-tenancy isolation:** shared schema, `TenantId` column on every
table, enforced via **EF Core global query filters**
(`modelBuilder.Entity<T>().HasQueryFilter(e => e.TenantId == _currentTenant.Id)`) so a
handler that forgets to filter by tenant can never leak cross-tenant data. This is
also the only option that stays compatible with the schema-per-*module* decision above
— schema-per-tenant would require schemas × tenants, and global query filters only
work cleanly against a single schema per entity type.

DB-per-tenant is kept as an **opt-in "Enterprise isolation" tier**, not the default —
offered only to regulated customers who contractually require physical data
separation, provisioned as a genuinely separate deployment (ties into §5's Model 3 and
the module-versioning note in §6.10), not a variant of the shared-DB code path.

---

## 5. Deployment models

```
Model 1 — Module SaaS:     tenant buys HRMS only. Good for small business.
Model 2 — Composable ERP:  tenant picks HRMS + Finance + GST + CRM + Inventory.
Model 3 — Full ERP:        everything, + AI/agents. Large enterprise.
```

---

## 6. Backend solution structure (.NET) — modular monolith

Do **not** start with one Web API project per module (Finance.Api, HRMS.Api,
Payroll.Api, …) — that's a distributed-systems problem (service auth, distributed
transactions, messaging, versioning, local dev, observability) you don't need on day
one. Start with a modular monolith; extract services later only when there's a
concrete reason (different runtime needs, independent scaling, team ownership split).

```
AdvancedERP.sln
│
├── src
│   ├── ERP.Api                  ← single Web API host; controllers only, no business logic
│   ├── ERP.Platform
│   │   ├── Identity
│   │   ├── MultiTenancy
│   │   ├── Authorization
│   │   ├── Subscription
│   │   ├── Entitlement
│   │   ├── Workflow
│   │   ├── Rules
│   │   ├── DynamicForms
│   │   ├── DMS
│   │   ├── Notification
│   │   ├── Audit
│   │   └── Search
│   │
│   ├── ERP.Modules
│   │   ├── HR
│   │   ├── Payroll
│   │   ├── Benefits
│   │   ├── Tax
│   │   ├── Finance
│   │   ├── GST
│   │   ├── EInvoice
│   │   ├── EWayBill
│   │   ├── CRM
│   │   ├── Sales
│   │   ├── Procurement
│   │   ├── Inventory
│   │   ├── Warehouse
│   │   ├── Manufacturing
│   │   ├── Asset
│   │   ├── Expense
│   │   ├── Project
│   │   ├── Service
│   │   └── SupplyChain
│   │
│   ├── ERP.Infrastructure     (Persistence, Messaging, Redis, Blob, Email, Security)
│   ├── ERP.Workers            (Payroll, TaxCalculation, Attendance, DeviceSync,
│   │                            Notification, DocumentProcessing, Report, GST,
│   │                            EInvoice, InventoryForecast, MRP, Outbox)
│   ├── ERP.Integrations       (Banking, GST, Payment, Biometric, Shipping, Communication)
│   ├── ERP.AI                 (Copilot, RAG, Agents, Tools, Guardrails)
│   ├── ERP.FaceService        ← separate service: different runtime/tech needs
│   └── ERP.DeviceAgent        ← separate service: runs on customer LAN
│
├── tests
│   ├── Unit, Integration, Architecture, Contract, Security, E2E
│
└── AdvancedERP.sln
```

### 6.1 Request flow within a module

Controllers never contain business logic — they dispatch into the module's own
layered stack:

```
ERP.Api Controller → Module.Application (Command/Query) → Module.Domain
                                                          → Module.Infrastructure → SQL
```

### 6.2 Module internal layout (example: HR)

```
ERP.Modules.HR
├── Domain          (Employees, Organisation, Employment, Recruitment, Onboarding,
│                    Offboarding, Leave, Attendance, Performance, Benefits)
├── Application      (Commands, Queries per subdomain)
├── Infrastructure   (Persistence, Repositories, Configurations)
└── API              (Controllers)
```

Payroll, Benefits, Tax, Finance, GST, CRM, Sales, Procurement, Inventory, Warehouse,
Manufacturing, Expense, Asset each follow the same Domain/Application/
Infrastructure/API shape as their own bounded context — even though they're
commercially bundled under HRMS or Finance for sales purposes.

**Explicitly not** classic `Controller → Service → Repository`: a flat Service layer
becomes a dumping ground as a module grows (Payroll alone has ~10 sub-features), and a
generic `Repository<T>` over EF Core just re-wraps what `DbContext`/`DbSet` already
gives you for free. Use CQRS (one Command/Query + handler per use case) inside
Application instead, with narrow repository **ports** per aggregate — not a
one-repository-per-entity free-for-all.

Concrete layout, Payroll module:

```
ERP.Modules.Payroll
├── Domain
│   ├── PayrollRuns/
│   │   ├── PayrollRun.cs                 (aggregate root — invariants live here)
│   │   ├── PayrollRunStatus.cs
│   │   └── IPayrollRunRepository.cs      (port — no EF Core reference)
│   ├── SalaryStructures/
│   │   ├── SalaryStructure.cs
│   │   └── SalaryComponent.cs
│   └── Payslips/
│       └── Payslip.cs
│
├── Application
│   ├── PayrollRuns/
│   │   ├── RunPayroll/
│   │   │   ├── RunPayrollCommand.cs
│   │   │   ├── RunPayrollCommandHandler.cs
│   │   │   └── RunPayrollCommandValidator.cs
│   │   └── GetPayrollRun/
│   │       ├── GetPayrollRunQuery.cs
│   │       └── GetPayrollRunQueryHandler.cs
│   └── Payslips/
│       └── GetPayslip/
│           ├── GetPayslipQuery.cs
│           └── GetPayslipQueryHandler.cs
│
├── Infrastructure
│   ├── Persistence/
│   │   ├── PayrollDbContext.cs
│   │   ├── Configurations/PayrollRunConfiguration.cs   (EF Core fluent config)
│   │   └── Repositories/PayrollRunRepository.cs        (implements the Domain port)
│   └── DependencyInjection.cs
│
└── API
    └── Controllers/PayrollController.cs   (maps HTTP → Command/Query only)
```

`PayrollController` never contains a calculation, a validation rule, or a query — it
only builds a Command/Query object and dispatches it (typically via MediatR):

```csharp
[HttpPost("run")]
public async Task<IActionResult> RunPayroll(RunPayrollCommand command)
    => Ok(await _mediator.Send(command));
```

Tooling convention for this shape in .NET: **MediatR** for Command/Query dispatch,
**FluentValidation** for validators, **EF Core** in Infrastructure only (Domain and
Application never reference `Microsoft.EntityFrameworkCore`). This is what keeps the
Domain layer unit-testable without a database — essential for statutory calculations
(§2.3) where correctness has to be verifiable in isolation.

### 6.3 Cross-module communication — events, not direct references

Modules must not reference each other's internal classes directly. Communicate via
domain events on a bus:

```
HR → EmployeeCreated → Event Bus → Payroll, Finance, Asset (subscribers)
```

Representative events: `EmployeeCreated`, `EmployeeOffboarded`, `AttendanceRecorded`,
`PayrollProcessed`, `SalesOrderCreated`, `SalesOrderApproved`, `InvoiceCreated`,
`PaymentReceived`, `PurchaseOrderCreated`, `GoodsReceived`, `SupplierInvoiceCreated`,
`StockAdjusted`, `StockReserved`, `StockoutDetected`, `ProductionOrderCreated`,
`ProductionCompleted`.

This is also what makes future extraction into microservices possible without a
redesign.

### 6.4 Reliability — outbox pattern

```
Transaction → Business Data + Outbox Event → Commit → Outbox Worker → Service Bus
```

Do not `Save SQL` then `Send Event` as two unguarded steps — use the outbox pattern
so an event is never lost or duplicated relative to the DB write.

### 6.5 Why not microservices from day one

A single cross-module call like `Payroll → Finance` becomes, under microservices:

```
Payroll API → Service Bus → Finance API → Transaction → Failure? → Retry? →
Duplicate? → Compensation?
```

A modular monolith keeps the transactional path simple while still preserving module
boundaries (enforced via architecture tests) — extract to real services only when a
module has a genuine reason to (Face/AI below are the exceptions from day one, since
their runtime requirements differ fundamentally).

### 6.6 Identity, SSO & MFA

**Decision:** use a managed CIAM (Customer Identity and Access Management) provider
rather than hand-rolling social login and MFA inside ASP.NET Core Identity. Given the
stack is already Azure-oriented (SQL Server, Service Bus), recommend **Microsoft Entra
External ID** (formerly Azure AD B2C).

**Primary API authentication mechanism: JWT Bearer**, uniformly — `ERP.Api` uses
ASP.NET Core's standard `AddAuthentication().AddJwtBearer(...)` middleware regardless
of which path issued the token. Entra External ID issues a standards-compliant JWT for
the SSO/MFA path; the self-managed fallback (ASP.NET Core Identity, if Entra is ever
dropped — see below) issues its own JWT from a local token endpoint. Business logic,
controllers, and the entitlement middleware in §3.4 only ever see a validated JWT
`ClaimsPrincipal` — they don't know or care which issuer produced it. This is what
keeps the fallback in §6.6 a config swap rather than an authorization-logic rewrite.

Why not pure self-managed (`AddGoogle` / `AddMicrosoftAccount` on ASP.NET Core
Identity)? Social login buttons alone are easy either way, but MFA, per-tenant
enterprise SSO (a large customer wanting to federate their own Entra/SAML IdP),
conditional access, and account-recovery flows all have to be built and maintained by
you under the self-managed path. Entra External ID provides these out of the box —
Google and Microsoft (personal + work/school) as federated identity providers,
built-in TOTP/SMS/email MFA, and a straight upgrade path to per-tenant enterprise
federation later. Trade-off: per-MAU cost beyond the free tier, and less control over
the login page than a fully custom UI.

Auth flow:

```
Angular SPA
   │  (OIDC Authorization Code + PKCE)
   ▼
Entra External ID
   ├── Google (federated IdP)
   ├── Microsoft Account (personal + work/school)
   ├── Local email/password
   └── MFA (TOTP / SMS / email OTP) — policy-enforced per tenant
   │
   ▼
ID Token + Access Token (JWT)
   │
   ▼
ERP.Api  → validates JWT (issuer, audience, signature)
         → ERP.Platform.Identity resolves subject → internal User
         → ERP.Platform.MultiTenancy resolves User → Organisation
         → ERP.Platform.Authorization resolves Role/Permission
```

**Provisioning:** first login from a new external identity triggers JIT (just-in-time)
provisioning of the internal `User`, keyed by `(IdentityProvider, ExternalSubjectId)`
— never by email alone, since emails can be reused or spoofed across providers.
Tenant resolution at signup is either an invite (invite link carries the target
`OrganisationId`) or self-signup (creates a new Organisation, user becomes its first
Admin).

**MFA policy:** platform default is MFA-optional for self-serve signups, but a tenant
Admin can mandate MFA org-wide via a per-organisation policy flag, enforced both at
the Entra conditional-access level and re-checked by `ERP.Platform.Authorization` on
login.

Platform data model addition:

```
IdentityProvider            — Id, Code (LOCAL, GOOGLE, MICROSOFT), DisplayName
UserIdentity                — Id, UserId, IdentityProviderId, ExternalSubjectId, Email, CreatedDate
OrganisationSecurityPolicy  — OrganisationId, RequireMfa, AllowedIdentityProviders, PasswordPolicy
```

**Fallback (only if Entra External ID is rejected later** — cost or Azure lock-in
concerns): ASP.NET Core Identity as the local IdP + `AddGoogle` / `AddMicrosoftAccount`
external handlers + built-in TOTP 2FA (`UserManager.GenerateTwoFactorTokenAsync`).
Fully self-hosted, but enterprise SSO/SAML and MFA UX become work you own. The same
JIT-provisioning and `UserIdentity` linking pattern still applies either way, so
switching later doesn't change the rest of the platform.

### 6.7 Services separated from the core API by default

- **ERP.FaceService** — detection, liveness, embedding, matching; feeds
  `AttendanceEvent` into the Attendance API.
- **ERP.DeviceAgent** — runs on the customer's LAN, bridges biometric devices to the
  ERP API over HTTPS.
- **ERP.AI** — Copilot/RAG/Agents call ERP business APIs as tools; agents never talk
  to SQL directly.

### 6.8 Path to extraction

```
Now:    Angular → ERP.Api (modular monolith)
Later:  Angular → ERP.Api (core modules) + Face API + AI API (already separate)
Later still: extract only modules with a real driver — e.g. Finance.Api, HR.Api,
             Manufacturing.Api, Inventory.Api — one at a time, not as a rewrite.
```

### 6.9 Real-time notifications — SignalR

**Decision:** self-hosted ASP.NET Core SignalR with a Redis backplane, not Azure
SignalR Service — kept in scope as the default since both pieces are free.

SignalR (the library) is free and open source — part of ASP.NET Core (MIT license).
Azure SignalR Service is a *separate, optional* paid managed offering that removes the
backplane ops burden; it has a free tier but scales in cost with connections. Since
SignalR itself is free either way, self-hosting it with a Redis backplane
(`Microsoft.AspNetCore.SignalR.StackExchangeRedis`, also free) avoids that paid
dependency entirely, at the cost of owning the Redis instance's uptime/scaling
yourself.

This reuses the Redis instance already justified for entitlement caching (see the
Redis discussion above) — no separate infrastructure is introduced just for
real-time notifications.

Why SignalR over plain SSE for this ERP: multi-tenant targeting (notify one
Organisation, one user, or everyone with a given permission) is a first-class SignalR
Group feature; SSE has no equivalent and that filtering would have to be hand-built.
SignalR also negotiates WebSocket → SSE → Long Polling automatically, so it already
behaves like SSE on restrictive corporate networks without giving up the Group
targeting.

```
ERP.Api instance A ─┐
ERP.Api instance B ─┼── Redis backplane (pub/sub) ── SignalR Hub ── connected clients
ERP.Api instance C ─┘
```

Platform module: `ERP.Platform.Notification` owns the Hub; other modules publish
notifications via domain events (§6.3) rather than calling SignalR directly, keeping
the same event-driven boundary used everywhere else.

### 6.10 Module versioning / migration strategy

**Resolved:** no in-app, per-tenant module version pinning. In the shared modular
monolith, every tenant runs against the same deployed code and schema version at any
given time — that's inherent to the shared-DB model locked in §4, so building support
for "tenant A on Payroll v2, tenant B still on Payroll v1" inside one running
deployment would be solving a problem the architecture doesn't actually have.

Instead:
- Schema changes are **additive/backward-compatible EF Core migrations** (new
  nullable columns, new tables) — never a breaking rename/drop in the same deploy that
  ships the code depending on it.
- Behavior changes that need a transition period use **feature flags**
  (`ERP.Platform.FeatureFlags`, mentioned in §6's Platform list), not schema
  versioning.
- Real version pinning only exists for the **Enterprise isolation tier** (§4) —
  customers on a dedicated deployment can stay on an older release because they're a
  separate deployment entirely, not because the shared platform supports mixed
  versions internally.

---

## 7. Frontend structure (Angular)

Mirrors the backend module boundaries; lazy-loaded per module with an entitlement
guard on the route, not just a hidden menu item.

```
erp-web/src/app/
├── core/            (authentication, authorization, tenant, subscription,
│                     entitlement, interceptors, guards)
├── shared/          (components, tables, forms, dialogs, pipes)
├── platform/        (workflow, notifications, documents, audit)
├── modules/         (hr, payroll, benefits, finance, gst, crm, sales, procurement,
│                     inventory, warehouse, manufacturing, asset, expense, reports)
└── app.routes.ts
```

Route guard chain: `Authenticated? → Tenant? → Module Enabled? → Permission? → Load Module`.

### 7.1 Styling — Tailwind CSS (preference, no component library)

**Decision:** Tailwind CSS alone, not paired with a component library (PrimeNG/Angular
Material rejected — utility-first only, per preference).

Implication to plan for: Tailwind gives layout/spacing/theming but no pre-built
components, so complex widgets that recur across almost every module — data tables
with sort/filter/paging, tree views (org chart, BOM), date pickers, multi-select —
need one of:

- Build them once in `shared/components` as internal Tailwind-styled components,
  reused across all modules (recommended — keeps a single design system, avoids
  redoing table/filter logic per module).
- Use **Angular CDK** (`@angular/cdk`) for the unstyled behavioral primitives (table,
  overlay, drag-drop, virtual scroll, a11y) and style them with Tailwind — CDK has no
  opinionated CSS, so it doesn't conflict with a Tailwind-only approach.
- Reach for **AG Grid** (unstyled/Quartz-lite theme, Tailwind for surrounding chrome)
  specifically for the heavy-data-grid screens flagged earlier (GL ledger, inventory
  ledger, GST returns) rather than building virtualized grids by hand.

Net: `shared/components` in the Angular tree (§7) becomes the load-bearing piece —
build the ERP's own Tailwind-based table/form/dialog primitives there once, early,
since every module will depend on them.

---

## 8. Decisions log

All items originally tracked as open are now resolved:

1. **Multi-tenancy isolation** — shared schema + `TenantId` + EF Core global query
   filters; DB-per-tenant kept as an opt-in Enterprise isolation tier. See §4.
2. **Feature/permission entitlement tables** — `Features`, `Permissions`, `Roles`,
   `RolePermissions`, `UserRoles`, `OrganisationFeatureOverrides`. See §3.2.
3. **Statutory rule generalization** — v1 scoped to India; `Country` column added to
   statutory tables now to avoid a rewrite if a second country is ever required. See
   §2.3.
4. **Module versioning / migration strategy** — no in-app per-tenant version pinning;
   additive EF Core migrations + feature flags; true version pinning only exists via
   the Enterprise isolation tier's separate deployment. See §6.10.
5. **GST triggering edges** — event subscription (Sales/Procurement publish, GST
   subscribes when enabled), not a hard module dependency. See §3.6.
6. **Auth provider** — Microsoft Entra External ID (CIAM) for SSO (Google + Microsoft)
   and MFA; self-managed ASP.NET Core Identity kept as documented fallback. See §6.6.
7. **Phasing/roadmap** — see §9 below.
8. **Data access** — EF Core for all transactional read/write paths, Dapper confined
   to Infrastructure for heavy reporting/bulk queries only. See §6.
9. **Frontend styling** — Tailwind CSS alone (no component library); shared
   Tailwind-based primitives (table, form, dialog) built once in `shared/components`.
   See §7.1.
10. **Real-time notifications** — self-hosted SignalR + Redis backplane (not Azure
    SignalR Service). See §6.9.
11. **Free trial** — 14-day trial as an `OrganisationSubscriptions.Status`, no
    separate system; background worker handles expiry, same enforcement path as a
    lapsed paid subscription. See §3.7.
12. **Payment gateway** — Razorpay (merchant entity is India-registered; Stripe
    restricts India-domiciled merchant onboarding and is cards-only there). Behind an
    `IPaymentGateway` port so a second gateway can be added later without a rewrite.
    See §3.8.
13. **Subscription pricing** — ⚠️ draft, needs market validation before launch. PEPM
    for HR-suite tiers (₹49/₹99/₹179 per employee/mo, Basic/Professional/Enterprise),
    per-user for business modules, flat transaction-volume tiers for GST/Compliance.
    See §3.5.
14. **Database engine** — SQL Server, decoupled from a specific hosting model (Azure
    SQL Database/Managed Instance, VM, or on-prem all work unchanged). See §4.
15. **Primary API auth mechanism** — JWT Bearer, uniform regardless of issuer (Entra
    External ID for SSO/MFA, or the self-managed fallback's own token endpoint). See
    §6.6.
16. **Admin Portal is in scope** — separate frontend app, separate
    `ERP.Modules.PlatformAdmin` backend module (the only one allowed to
    `IgnoreQueryFilters()` across tenants), separate `[RequirePlatformStaff]`
    authorization, separate identity (Entra ID workforce accounts, not Entra
    External ID). MVP runs alongside Phase 1, not after it. See §10.

---

## 9. Phasing / roadmap

Build order follows the platform's own growth story (§3.5): HRMS → Payroll → Benefits
→ Finance → GST → Inventory → Manufacturing. Each phase should be shippable/sellable
on its own — this is a composable SaaS, not a big-bang release.

```
Phase 1 — Foundation
  Platform Core: Identity/SSO/MFA, Tenant, Subscription (incl. 14-day free
  trial, §3.7), Module/Feature Entitlement, RBAC, Audit
  HRMS core: Employee, Attendance, Leave, ESS

Phase 2 — HRMS Enterprise
  Payroll, Benefits & Retirement (EPF/EPS/ESI/NPS/Gratuity), Tax (India)

Phase 3 — Finance
  General Ledger, Accounts Payable, Accounts Receivable, Banking, Journals

Phase 4 — Compliance
  GST, E-Invoice, E-Way Bill (built on Phase 3's Finance + event subscriptions
  from Sales/Procurement per §3.6)

Phase 5 — Revenue
  CRM, Sales

Phase 6 — Supply Chain
  Procurement, Inventory, Warehouse

Phase 7 — Manufacturing
  BOM, Routing, Work Orders, MRP (depends on Phase 6)

Phase 8 — Extensions
  Asset Management, Expense Management, Project Management,
  AI/Copilot, Face/Biometric Attendance
```

Rationale: Phases 1-2 alone are a sellable "HRMS Enterprise" product (§3.5's tier
already assumes this scope) and validate the entitlement/dependency engine (§3) on a
real module before Finance and its downstream GST/Manufacturing chain are built on
top of it. Phase ordering also matches the module dependency graph (§3.1) — nothing in
a later phase is a hard dependency for an earlier one.

**Runs alongside Phase 1, not after it:** an MVP slice of the Admin Portal (§10) —
tenant list, entitlement view, manual trial extension — needs to exist as soon as
real signups do. Without it, the only way to see who signed up or fix a stuck trial
is a direct database query, which doesn't scale past the first few customers.

---

## 10. Admin Portal (Platform Ops Console)

Everything built so far is **tenant-scoped by design** — `ITenantContext`, EF Core's
global query filters (§4), `[RequireModule]`/`[RequirePermission]` (§3.4) — a request
always operates inside one organisation's data. The Admin Portal is the deliberate
exception: an internal tool, used only by your own team, that needs to see and manage
*all* organisations at once. It is not a bigger version of the tenant-facing app; it's
a separate surface with a separate identity path and its own authorization model.

### 10.1 Capability areas

1. **Customer/Tenant management** — list/search all Organisations; view subscription
   status and module entitlements (§3.2, §3.7); manually activate/deactivate a
   module; extend or end a trial; suspend an organisation; impersonate a tenant user
   for support (every impersonation session audit-logged, no exceptions).
2. **Subscription & billing oversight** — Razorpay payment/invoice history (§3.8),
   MRR/revenue view, failed-payment (`PastDue`) queue for manual follow-up, plan
   overrides that fall outside the standard self-serve flow.
3. **Platform analytics / data visualization** — signups over time, trial→paid
   conversion rate, active tenants per module (which modules are actually driving
   revenue), churn, feature usage. This is the "data visualization" piece — a
   reporting layer over the same Platform/HR/Payroll/etc. schemas, not a new data
   store.
4. **Platform configuration** — manage the Module/Feature/Permission catalog (today
   these are hardcoded string codes in application code, e.g. `"HR"`,
   `"Employee.Create"` — an admin UI eventually needs a real catalog behind it, not
   just code), manage plan tiers/pricing (§3.5), feature flags (§6.10).
5. **Support & compliance tooling** — audit log viewer (`ERP.Platform.Audit`, §6),
   data export/deletion requests.

### 10.2 Architectural placement

**Separate frontend app**, not a section bolted onto the customer-facing Angular SPA
(§7). Shipping cross-tenant admin code in the same JS bundle customers download is a
real security smell — a determined customer can read your client-side code. Reuse the
same stack for consistency (Angular + Tailwind, §7.1) as its own deployable, e.g.
`erp-admin`.

**Separate backend surface**, not new controllers bolted onto existing ones. A new
module, `ERP.Modules.PlatformAdmin`, following the same Domain/Application/
Infrastructure shape as every other module (§6.2) — but its queries deliberately call
`IgnoreQueryFilters()` against the relevant `DbContext`s to see across tenants, and
every such query is confined to this one module. No other module is ever allowed to
bypass the tenant filter.

**Separate authorization: `[RequirePlatformStaff]`**, structurally parallel to
`[RequireModule]`/`[RequirePermission]` (§3.4) but checking a platform-level staff
claim, never an `OrganisationId`-scoped permission — a platform admin is not "a user
with elevated permissions in some organisation," they're a different kind of
principal entirely.

**Separate identity: Microsoft Entra ID (workforce), not Entra External ID.** §6.6's
Entra External ID is a CIAM product for *customer* identity (Google/Microsoft social
login, self-serve signup). Internal staff should authenticate via your own company's
Microsoft 365 work accounts through standard Entra ID — mixing the two up (letting a
customer-facing signup flow reach admin surfaces) is a common and dangerous mistake.
The same JWT Bearer mechanism (§6.6) still applies uniformly — only the issuer and
the claim it grants (`platform_staff` vs `tid`+org roles) differ.

```
Internal staff → Microsoft 365 work account → Entra ID (workforce)
                                                      │
                                                      ▼
                                          JWT with platform_staff claim
                                                      │
                                                      ▼
                                    ERP.Api → [RequirePlatformStaff]
                                                      │
                                                      ▼
                              ERP.Modules.PlatformAdmin (IgnoreQueryFilters)
                                                      │
                                                      ▼
                        Organisations / Subscriptions / all tenant schemas (read)
```

### 10.3 What this is not

Not a place for tenant business data entry (that's the tenant-facing app, §7), not a
superset of every module's UI, and not where support staff fix a customer's payroll
run directly — impersonation (with audit trail) exists precisely so support actions
happen *through* the same tenant-scoped path everyone else uses, not around it.

---

## 11. Summary

```
                ┌─────────────────────┐
                │    Angular SPA      │
                └──────────┬──────────┘
                           │
                    ┌──────▼──────┐
                    │  ERP.Api    │
                    │  .NET       │
                    └──────┬──────┘
                           │
       ┌───────────────────┼─────────────────────┐
       │                   │                     │
   PLATFORM             BUSINESS                 AI
   Identity              HR / Payroll / Benefits  Copilot
   Tenant                Finance / GST / Sales    Agents
   RBAC                  CRM / Procurement        RAG
   Subscription          Inventory / Warehouse    ML
   Workflow              Manufacturing
   Rules                 Asset / Expense
   DMS / Audit
                           │
                   ┌───────▼────────┐
                   │ SQL Server     │
                   │ schema-per-    │
                   │ bounded-context│
                   └───────┬────────┘
                           │
                 ┌─────────▼─────────┐
                 │ Azure Service Bus │
                 └─────────┬─────────┘
                           │
                  ┌────────▼─────────┐
                  │ Background       │
                  │ Workers          │
                  └──────────────────┘

Separate from the core API from day one: Face Service, Device Agent, AI/ML.
```

One Web API initially, many strongly isolated modules inside it, entitlement enforced
server-side at every request, events (not direct references) between modules.
