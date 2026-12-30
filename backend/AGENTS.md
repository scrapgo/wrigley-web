# ScrapGo Core API (Downstream Backend)

## Architectural Overview

The `ScrapGo.Core.Api` is a Modular Monolith built with **.NET 10** and **PostgreSQL**. Its primary responsibility is acting as a secure, high-performance **Identity Hub and Intelligent Proxy** for **Quickbase**.

While Quickbase remains the System of Record for core business entities (Suppliers, Loads, Pricing, Carriers, and Media), this API abstracts Quickbase behind a clean domain layer, injecting governance, role-based access control, and aggressive caching to bypass Quickbase performance limits.

## Core Design Principles

1. **Proxy & Abstraction Layer:** The API translates clean domain requests into Quickbase API calls. The frontend never talks directly to Quickbase.

2. **PostgreSQL as Infrastructure & Governance:** Postgres strictly manages internal app state: Users, Roles, Permissions, Quickbase Definitions, Access Control lists, Action History, and Query Builder Metadata/Caches.

3. **Smart Caching & Query Builder:** To combat Quickbase latency, the Query Builder service caches query metadata and results in Postgres, serving cached data unless a configurable Time-To-Live (TTL) expires.

4. **Security-First:** Stateless JWT authentication (Google Cloud Identity Platform) with Role-Based Access Control (RBAC) enforced before any request hits Quickbase.

## Postgres Database Scope (Stored Locally)

- **Identity & Access:** Users, Roles, Permissions, Quickbase Table Access.

- **Audit & Governance:** QuickBase Action History, System Audit Logs.

- **Performance:** Quickbase Query Builder Service (saved query metadata and result caches).

## Quickbase Scope (External System of Record)

- Suppliers, Loads, Load Media (Attachments), Pricing Indexes, and Carriers.

## Tech Stack

- **Framework:** .NET 10 LTS (ASP.NET Core Web API, controllers), C# 14 (the net10.0 default)

- **Database:** PostgreSQL with EF Core via `Npgsql.EntityFrameworkCore.PostgreSQL`, snake_case via `EFCore.NamingConventions`

- **External Integration:** Quickbase REST API, via the QuickbaseEngine module (`IQuickbaseQueryService` over a typed, Polly-resilient `IHttpClientFactory` client)

- **Hosting:** Google Cloud Run (container from `Dockerfile`), Cloud SQL Postgres 16, Secret Manager; infrastructure as code in `infra/terraform/`, CI/CD in `cloudbuild.yaml`

- **Authentication:** GCIP ID tokens validated as JWT Bearer (RS256, 1-hour lifetime cap)

- **Tests:** xUnit + `WebApplicationFactory<Program>` + Testcontainers Postgres

## Solution Layout

```
ScrapGo.Core.slnx
Directory.Build.props      # net10.0, Nullable, ImplicitUsings, TreatWarningsAsErrors
Directory.Packages.props   # central package versions (transitive pinning on)
infra/
  terraform/                                    # GCP infrastructure (Cloud Run, Cloud SQL, Secret Manager, Artifact Registry, Cloud Build)
src/
  ScrapGo.Core.Api/                             # host / composition root only: Program.cs, Composition/, appsettings, Properties/launchSettings.json
  Shared/
    ScrapGo.Core.Shared.Kernel/                 # cross-module contracts (IAuditLog<TModule>, AuditEvent). No EF.
    ScrapGo.Core.Shared.Infrastructure/         # audit schema + AuditDbContext, Postgres conventions, ProblemDetails helpers
  Modules/
    <Module>/
      ScrapGo.Core.Modules.<Module>.Domain/          # entities, enums. Zero package/project references.
      ScrapGo.Core.Modules.<Module>.Application/     # handlers, DTOs, repository/external-service interfaces
      ScrapGo.Core.Modules.<Module>.Infrastructure/  # DbContext (own schema), repositories, external clients
      ScrapGo.Core.Modules.<Module>.Api/             # controllers + middleware; references Application only
tests/
  Modules/
    ScrapGo.Core.Modules.<Module>.IntegrationTests/   # one test project per module; no per-module wrapper folder
      Fixtures/                                       # shared test infrastructure: fixtures, seed helpers, fakes, test-only controllers
      <Feature>/                                      # mirrors the module's src feature folders (e.g. Users/, Roles/, Queries/)
```

Every project, test projects included, has a `GlobalUsings.cs`, and each namespace matches its folder path.

Naming: folder name == project name == assembly name == root namespace, always prefixed `ScrapGo.Core.` (the `ScrapGo.Core.Api` product name; the frontend is `ScrapGo.Portal.Web`).

Composition: `Program.cs` only calls `AddScrapGoModules(config)`, `AddScrapGoHosting()` and `RunScrapGoAsync(args)` (in `src/ScrapGo.Core.Api/Composition/`). `RunScrapGoAsync` runs a one-shot operator command when `args` names one (`ScrapGoCommands`, e.g. `bootstrap-site-admin`), and otherwise applies `UseScrapGoPipeline()` and serves HTTP. To add a module, add one private `Add{Module}Module` call in `ScrapGoModulesServiceCollectionExtensions`; each module keeps its own `Add{Module}Application`/`Add{Module}Infrastructure` extensions.

Migrated modules: **Identity**: GCIP auth, user provisioning, the disabled-user gate, global roles and the permission catalog, and the `[RequirePermission]` engine.

**QuickbaseEngine**: implements `IQuickbaseQueryService`, cache-aside over the Quickbase REST API, backed by `quickbase.query_caches`. Its Api project has no controllers.

**Suppliers** (Application, Infrastructure, Api; no Domain or database, since Quickbase owns the data): read endpoints over the Quickbase Suppliers table `bqrcgnatz`, under `/api/suppliers`, every route (dropdowns included) behind `[RequirePermission(SupplierPermissions.ViewAll, SupplierPermissions.ViewOwn)]`. `suppliers.view_all` sees every supplier; `suppliers.view_own` only the caller's linked Record IDs (B13).
- `GET /api/suppliers` returns names sorted by name, with `search`, `skip` and `top` (1–1000, default 100). A scoped caller's query gets `({3.EX.'id'}OR…)AND` in front (`SuppliersTable.NamedLike`); an empty scope is an empty page (`freshness.source` `None`) without a Quickbase call.
- `GET …/suppliers/{recordId}` returns one supplier's details, and each `GET /api/suppliers` item is the same full record (`SuppliersTable.DetailFields`, about 200 fields). The original 19 fields stay top-level. The rest of the table is grouped: `profile`, `address`, `lead`, `mainContact`, `relatedContact`, `activity`, `deals`, `distances`, `shipping`, `settlement`, `targetPricing`. The sub-endpoints' views are nested as well: `callProspectStatus`, `yardCapabilities`, `targetPricingProgressRail`. Read-only dropdowns are returned as exact text, and "Yes"/"No" formulas (325, 388, 393) as bools. Left out on purpose: dblinks, button/URL formulas (some embed app tokens), HTML/email-template formulas, file attachments and Quickbase housekeeping formulas (GetRecords duplicate checks, Today/Now/User, text slicing, trigger checkboxes).
- `GET …/suppliers/{recordId}/call-prospect-status` returns call & prospect status (fields 197, 192, 193, 236, 181, 238, 97).
- `GET …/suppliers/{recordId}/yard-capabilities` returns yard capabilities (13 checkboxes).
- `GET …/suppliers/{recordId}/target-pricing-progress-rail` returns Target Pricing — Progress Rail (text, currency and numeric fields 352, 342, 336, 337, 339, 340, 341, 346, 345, 347, 348, 349, 358, 363, plus the Calculate Supplier Pricing modal's 8 Account, 343 Related Target Price, 344 consumer account, 351 Target Cost of Freight and 353 Target Offer Margin).
- **Supplier writes** (`SupplierWritesController` → `SupplierWriteService` → `ISupplierWriter`, Infrastructure `QuickbaseSupplierWriter` + `SupplierRowBuilder`):
  - `POST /api/suppliers` creates (needs `suppliers.edit_all`; 201 + Location). Optional `Idempotency-Key` (scope `supplier-create:{uid}`); the insert's `DuplicateCheck` is Account + street address + Date Created since the request (epoch ms).
  - `PUT /api/suppliers/{recordId}` updates (`suppliers.edit_all`, or `suppliers.edit_own` for a supplier in scope; out of scope is 404 before any Quickbase call). The top-level fields are always replaced; each nested group sent replaces all its fields (null clears: `""` for text/dropdowns/dates/users, null for numbers, false for checkboxes); groups not sent are untouched.
  - `PUT /api/suppliers/{recordId}/target-pricing-progress-rail` writes only 336, 337, 339, 340, 341; the rest of the view (formulas 342, 346; lookups of 343) is ignored if sent.
  - Bodies are `SaveSupplierRequest` / `SupplierTargetPricingProgressRailInput` (Application `SupplierWriteContracts.cs`); read-only and unknown properties are ignored, so a client can send back what it read. `SupplierWriteValidator` normalizes closed dropdowns (State, Country, Region, House Account, Latest Lead Status, Call Status, Terms, Target UOM) and returns field errors keyed by camelCase JSON path (400 `invalid_supplier`).
  - Every row is checked against `SuppliersTable.Writable` (stored fields only). Updates go through `IQuickbaseRecordWriter.UpdateAsync` (merge on field 3).
  - After a write, `ISupplierSource.RefreshAsync` re-reads the detail and the four per-supplier views with `forceRefresh`; list pages stay cached until the TTL. A failed re-read still returns 2xx with `supplier: null`.
  - The `supplier_edit` feature is seeded Targeted with no targets, so nobody can write until an admin targets users or turns it On. Last write wins (no version check); no audit rows (the module has no database).
- `GET …/suppliers/{recordId}/in-stock-items` returns the supplier's items from the **In-Stock Items** table `bscpxjrw3` (`{15.EX.'<recordId>'}`), for Materials Pricing: a list with four dropdowns (`InStockItemDropdowns`; field 10 is returned as both `packaging` and `prep`). An empty list, never 404.
- `GET …/suppliers/{recordId}/contacts` returns the supplier's contacts from the **Contacts** table `br8imsxs2` (`{29.EX.'<recordId>'}`), main contact first (sorted in the API). An empty list, never 404.
- `GET …/suppliers/{recordId}/call-notes-history` returns the supplier's notes from the **Call Notes** table `br8tgw3tp` (`{19.EX.'<recordId>'}`), newest first (sorted in the API). An empty list, never 404.
- `GET …/suppliers/{recordId}/linked-its-dispatch-records` returns the ITS dispatch records linked to the supplier from table `bspsb9kpm` (`{366.EX.'<recordId>'}`), newest ship date first; `consumer` is "Consumer - City, State". An empty list, never 404. `status` (repeatable, a status's exact text) adds `AND{8.EX.'…'}` (OR-ed in parentheses for several); without it every status is returned. Unknown text is 400 `invalid_status`. Each record also carries every field on the ITS Dispatch load form (`DispatchRecordsTable.FormFields`), with these caveats:
  - Scale Ticket # is field 502 ("Receiving ID"); 501 is BOL #.
  - Dead Freight is 570 ("Dead Freight Lump Sum Distributed").
  - 559 is a "True"/"False" text formula, read as a bool.
  - Field 22 ("Carrier") links to Consumers, so 28 stays the carrier.
  - Blank values are null.
  - `paymentStatus` is derived by `SupplierPaymentService.ClassifyPayment`, because ITS Dispatch has no paid flag, check number or paid amount:
    - `Paid`: a counted status (default Delivered) with Payment Date (572) on or before today.
    - `Scheduled`: a later Payment Date.
    - `Unscheduled`: no Payment Date.
    - `NotApplicable`: any other status, such as Pending.
  - Replace that one function when a real payment source exists.
- `GET …/suppliers/{recordId}/other-prospect-information` returns Other Prospect Information (Documents & Other): Suppliers fields 77, 152, 175, 157 (text) and 215 (checkbox), plus `latestActivity` from the **Call Notes** table `br8tgw3tp` (`{19.EX.'<recordId>'}`, field 1 descending, top 1; fields 3, 19, 57, 1), or `null` when there is none. This is two queries, because Quickbase can't join: an unknown supplier gives 404 without the second query, and `freshness` is the less fresh of the two.
- `GET …/suppliers/{recordId}/dashboard-stats` returns the supplier Dashboard's stats. They are worked out in the API from the supplier's delivered loads in ITS Dispatch `bspsb9kpm`:
  - **Query:** `{366.EX.'<recordId>'}AND{8.EX.'Delivered'}`, fields 3, 366, 8, 6, 21, 15, 386, 572, 512, 514, newest Del Date (15) first. Every page is read (`top` 1000, advancing by `metadata.numRecords`).
  - **Every dollar total sums Payment Amount (386)** (`DispatchRecordsTable.PaymentAmount`). A blank 386 adds 0 and logs a warning.
  - **`totalPaidYtd` / `pendingPayment*`:** from `SupplierPaymentService.Summarize`, the one place payment totals are worked out.
    - Paid YTD: a Payment Date (572) between Jan 1 and today.
    - Pending: a Payment Date after today, or none.
    - A load paid in an earlier year counts in neither.
  - **`loadsLast90Days` / `deliveredBefore90Days`:** split by Del Date (15).
  - **`deliveredLast90DaysAmount` / `deliveredBefore90DaysAmount`:** the same two sets of loads, summed by 386.
  - **Counted statuses:** only loads with a counted status are used, by every stat. The query still selects 514, which no stat uses any more.
  - **`currentOffer`:** Suppliers field 346 if it is above 0, otherwise the latest load's Buy Price (512), otherwise `null`. `currentOfferSource` says which.
  - **"Today"** is in `Suppliers:Dashboard:BusinessTimeZone` (default `America/Chicago`). The statuses counted come from `Suppliers:Dashboard:Statuses` (default `Delivered`): Pending rows repeat delivered rows' PO numbers.
  - **`status`** (repeatable, exact text) replaces the configured statuses for one request; unknown text is 400 `invalid_status`. The portal's dropdown takes its options from `GET /api/suppliers/linked-its-dispatch-records/status-filters`: every status but Test and Test2.
  - **Without loads** the supplier gets zeros and nulls, not 404. An unknown supplier is 404 before ITS Dispatch is queried.
- `GET …/suppliers/{recordId}/consumer-distances` returns the Consumer Distances tab: every consumer within a radius of the supplier, from the **Distances** table `brxnbvefa` (one row per supplier–consumer pair, `DistancesTable`):
  - **Query:** `{8.EX.'<recordId>'}AND{66.GT.0}AND{66.LTE.<radius>}`, sorted by 66 ascending, every page. Field 66 is Haversine Miles (straight-line). `radiusBasis=route` uses 30 (road miles) in both places instead. `GT.0` drops pairs the nightly script hasn't calculated yet. `radius` is 1–3000, default 500.
  - **Prices:** 77/78/71/75 (buy price, UOM, effective date, PO) are multi-text GetRecords formulas on the Consumer Price Sheet, so they never go in a where clause. They are read as lists (an array, or one string split on `;` or newlines; `DistancesTable.MultiText`) and zipped by position into `prices[]` by `ConsumerDistancePrices.Parse`. Lists of different lengths keep the shortest and log a warning. The newest effective date comes first, and the row's `buyPrice`/`uom`/`effectiveDate`/`po` are `prices[0]`.
  - **Filters, search, sort, paging** (`ConsumerDistanceFilter`, pure) run in the API on the radius set; there is no push-down. The cache is the Quickbase query cache: the same query means the same cache row. Empty values sort last in both directions. A bad value is 400 `invalid_query` with a detail naming the parameter; a malformed number or date is model binding's 400.
  - `totalConsumers` is the radius set (the badge), and `filteredCount` is after the filters.
  - The supplier is read first (404 for an unknown or out-of-scope one; it also gives `supplierAccount` when there are no rows). No rows is 200 with an empty list.
  - `GET …/consumer-distances/filter-options` (`radius`, `radiusBasis`) runs the same query and returns the distinct lists and min/max ranges for the dropdowns and sliders.
- `POST …/suppliers/{recordId}/deals` (**Submit a Deal**, `SupplierDealsController`, `deals.submit`) creates a Quickbase **Deal Opportunity** (`br8c2fswd`) for the route's supplier (field 34; never a body value), plus its **Deal Inventory** line (`bscpxjrw3`: 11 deal, 7 quantity, 8 unit; 9 is a formula) that Good Deal scoring (59) reads. Full contract, mapping and open items: [`SUPPLIER-DEALS.md`](SUPPLIER-DEALS.md).
  - `DealSubmissionService`: permission and scope first (404 out of scope, no Quickbase call), then `DealRequestValidator` (field errors keyed by camelCase property), the `Idempotency-Key` claim, the deal insert, the inventory line (its failure leaves the deal: `inventoryLineCreated: false`), the agent status re-read.
  - Codes → exact Quickbase choices live in `SupplierPortal:Deals` (`DealOptions`, checked at startup by `DealOptionsValidator`); a code with `Quickbase: null` (Cast Iron Motors) is refused with a field error. `DealQuantityParser` reads the free-text quantity and price; it never guesses.
  - `DealOpportunityFields.Writable` / `DealInventoryFields.Writable` are allow-lists: a lookup (51), formula or built-in is refused before sending. Multi-selects (22, 24) are always arrays.
  - `GET /api/suppliers/deals/options` lists the form's codes and labels in order.
- **Swagger pick lists:** both `status` parameters stay `string[]` (the exact text binds, e.g. `On Route`). `[OpenApiAllowedValues(typeof(DispatchStatusFilterValues))]` lists `DispatchStatuses.FilterOptions` as the schema's `enum`, so Swagger UI shows a multi-select. The attribute is in Shared.Infrastructure/Web and `AllowedValuesParameterFilter` is in the host. Give other dropdown query parameters an `IOpenApiAllowedValues` source the same way.
- All of them share `SupplierService.ReadRecordAsync`: the access check, then 404 `supplier_not_found` for a record outside the caller's scope (before Quickbase is called, and indistinguishable from a missing one), then 404 / 502.
- `ISupplierSource` (Application) is implemented by `QuickbaseSupplierSource` (Infrastructure), which holds the field ids (`SuppliersTable`) and the JSON mapping.
- Errors: 403 `missing_permission`, 404 `supplier_not_found`, 502 `quickbase_unavailable`.
- **Every supplier dropdown is sent and accepted as its exact text.** Each enum member carries the text in `[JsonStringEnumMemberName("…")]`, which is the single source for the JSON value, the label (`DropdownCatalog<TEnum>.FromJsonNames()`) and the Quickbase text.
- **Payment terms** are the `PaymentTerms` enum (Application), e.g. `"Net 5"`.
  - `PaymentTermsCatalog` holds the labels, which are also the exact Quickbase text in field 320. `QuickbasePaymentTerms` (Infrastructure) converts them.
  - Unknown Quickbase text is returned as `null` and logged.
  - To add a value: append it and its label. Never rename one.
  - `GET /api/suppliers/payment-terms` lists the dropdown options.
- **Dropdown fields** (last call result 193, supplier objection 236) are enums with a `DropdownCatalog<TEnum>` of labels.
  - Each label is the exact Quickbase text. `QuickbaseDropdowns` converts in both directions.
  - Unknown Quickbase text is returned as `null` and logged.
  - Options are served at `GET /api/suppliers/last-call-results` and `GET /api/suppliers/supplier-objections`.
  - New dropdowns follow this pattern.
- **Dead freight** is the `DeadFreight` enum: `"Exempt"` and `"Not Exempt"`.
  - Quickbase field 321 is a checkbox: **checked is `NotExempt`**, unchecked `Exempt` (despite the legacy name `DeadFreightExempt`). `QuickbaseDeadFreight` (Infrastructure) converts it.
  - `GET /api/suppliers/dead-freight` lists the dropdown options.

**Proxy modules** (Suppliers, and later Freight and others) follow the Suppliers shape:
- They reach Quickbase only through `IQuickbaseQueryService` and check the caller through `IUserContext`. Both contracts live in **Shared.Kernel** (`Shared.Kernel.Quickbase`, `Shared.Kernel.Security`), so no module references QuickbaseEngine's or Identity's projects.
- They check permissions with `IUserContext.HasPermissionAsync`, and filter suppliers by `IUserContext.GetSupplierScopeAsync` (`SupplierScope.All` with `suppliers.view_all`, the caller's linked Record IDs with `suppliers.view_own`, `None` otherwise).
- They name Identity's permissions by string, with a spec pinning that string to Identity's `Permissions`.

## Quickbase Query Cache (QuickbaseEngine module)

- **Always go through `IQuickbaseQueryService`** (the contract is in `Shared.Kernel.Quickbase`, with `QuickbaseQuery` and `QuickbaseApiException`), never `IQuickbaseClient` or `HttpClient` directly from a controller. The service hashes the query (`QueryKey`: SHA-256 of the realm plus the canonical query JSON), serves a cache row younger than `Quickbase:QueryCache:Ttl` (default 15 minutes), and otherwise calls Quickbase and upserts the row (`INSERT ... ON CONFLICT`, where the newest response wins).
- **Failures are never cached.** With `Quickbase:QueryCache:ServeStaleOnError` (on by default), a failed refresh serves the expired row instead, flagged `StaleCache`.
- **UserContext gate.** `QuickbaseQueryService` checks `IUserContext` (defined in Shared.Kernel, implemented by Identity) before reading the cache or calling Quickbase. An unauthenticated or non-active caller gets `UnauthorizedAccessException`, which the host returns as 403 `access_denied`. That check is the floor. One Quickbase credential serves all users and cache rows are shared, so table-level access (`IUserContext.HasPermissionAsync`) must still be checked by the caller until the Quickbase table-access model exists.
- **Configuration:** `Quickbase__RealmHostname` and `Quickbase__UserToken` (a secret, from Secret Manager) are validated on first use, not at startup. Never read `QuickbaseOptions` from anything that runs at startup, or every host will need the credentials to boot.
- **Resilience (Polly v8, `AddStandardResilienceHandler`):** transient failures (408, 429 honoring `Retry-After`, 5xx, network errors, timeouts) are retried with exponential backoff and jitter; other 4xx responses are not. There is also a per-attempt timeout, a total timeout and a circuit breaker. Tune them with `Quickbase__Timeout` (per attempt), `Quickbase__MaxRetryAttempts` and `Quickbase__RetryBaseDelay` (`QuickbaseResilienceOptions`). Retries are safe only because every call on this client is a read; give any future write call a pipeline with `Retry.DisableForUnsafeHttpMethods()`.
- **Changing the canonical query shape:** bump `QueryKey.Version`, which orphans the old keys.
- **Writes (`IQuickbaseRecordWriter`, Shared.Kernel; `QuickbaseRecordWriter`):** inserts go through their own named client (`QuickbaseWrite`) whose pipeline never retries; the writer decides. A 2xx is a success only with `createdRecordIds` and no `metadata.lineErrors`. 429 is retried after `Retry-After` (capped by `Quickbase:Write:MaxRetryAfter`). A 5xx or no response is retried only after the insert's `DuplicateCheck` query finds nothing (a found record is the result); without a duplicate check, or when the check fails, nothing is retried. Other 4xx fail at once. Updates (`UpdateAsync`: `mergeFieldId: 3`, every row carries field 3) are idempotent, so 429, 5xx and timeouts are retried without a duplicate check; any created record, line error, or fewer updated + unchanged ids than rows is a failure. `Quickbase:Write:*` tunes attempts (3), delays and the 15-second timeout. Values are never logged.
- **Idempotency (`IIdempotencyStore`, `quickbase.record_writes`):** a write's `Idempotency-Key` is claimed per scope (e.g. `deal:17511`) with one atomic `INSERT … ON CONFLICT`, completed with the response, or abandoned on failure. A completed key replays its response for `Quickbase:Write:IdempotencyRetention` (24 hours); a claim never completed can be taken over after `IdempotencyClaimTimeout` (5 minutes).
- **`quickbase-fields` host command** (read-only): `dotnet run --project src/ScrapGo.Core.Api -- quickbase-fields --table <id> [--field <fid>]` prints a table's fields, modes and choices; `--values <fid>` prints a field's distinct values. Map a table with it before writing to it.

## Authorization Model (Identity module)

The model is specified in [`../docs/ACCESS-MODEL.md`](../docs/ACCESS-MODEL.md); read it before touching authorization. In code:

- **Rule:** `can(user, p)` = Active user AND a role grants `p` AND `p`'s feature is on for them (On, or Targeted at the user or one of their roles). `AccessContext` (Application/Access) applies it; `EfAccessContextProvider` loads it in one query; `MemoryAccessCache` keeps it 30 seconds per UID; `ICurrentAccess` loads it at most once per request.
- **Endpoints:** `[RequirePermission(anyOf…)]` (Shared.Infrastructure/Authorization, usable from any module) with keys from `Permissions` (Domain). Never check role names; the only role-key literals are in `DefaultRoleNames`. Denials are 403 `missing_permission` plus an `access.denied` audit row. Other modules use `IUserContext` (`HasPermissionAsync`, `GetSupplierScopeAsync`).
- **Sign-in:** `POST /api/session` is the only place users are created (Internal from a verified Google Workspace sign-in on `INTERNAL_HD_ALLOWLIST`, External from an invitation); `GET /api/me` returns `{ user, roles, permissions, features }`. The disabled-user gate returns 403 `account_disabled`.
- **`deals.submit`** (feature `supplier_deals`, toggleable) is the one write external users hold: granted to `user`, `scrapgo_user` and `site_admin`. Switching the feature off withdraws Submit a Deal.
- **Admin APIs** under `/api/admin`: users, invitations, roles and permissions, features, audit (section 9 of the spec). Each change commits with its audit row and evicts cached access: `EvictUser` for one user, `EvictAll` for role-permission and feature changes.
- **Guards:** no self-disable; same-type roles only; never remove the last active Site Admin (row lock on `site_admin`); supplier links and invitations for External users only; locked features refuse changes (409 `feature_locked`).
- **First Site Admin:** the `bootstrap-site-admin --uid <uid>` host command, refused while an active Site Admin exists.
- **External users' MFA** is behind `Identity:RequireMfaForExternalUsers` (off). When on, an External user's every request needs a GCIP second factor on the token, or an email code verified for this sign-in (`MfaService`, `identity.mfa_challenges`, keyed by user and the token's `auth_time`): `POST /api/session/mfa/send` emails a 6-digit code (10 minutes; one a minute, five per sign-in), `POST /api/session/mfa/verify` checks it (five wrong codes lock it). Those two are exempt from the gate; everything else is 403 `mfa_required`. Internal users are never asked.
- **Invitations** expire after `Invitations:Lifetime` (15 minutes). The anonymous `POST /api/invitations/lookup` and `POST /api/invitations/renew` (`PublicInvitationsController`) let an invitee see and renew an expired external invitation; admins resend Pending or Expired ones.
- **Idle sign-out** is frontend only (`IdleTimeout`): 5 minutes without activity, with a 60-second countdown. The API doesn't enforce it.
- **A FallbackPolicy** requires an authenticated caller wherever an endpoint has no authorization metadata. Only `/healthz` and `/healthz/ready` are anonymous.

## Rules

- **Layering:** Api → Application → Domain; Infrastructure → Application. Only the `ScrapGo.Core.Api` host references Infrastructure. A module never references another module's projects. Refer to another module's data by id only (no cross-module navigations or FKs).
- **Controllers:** parse the request, call one Application handler, map the outcome. No business logic, no `DbContext`, no `HttpClient`, no repositories. Errors are RFC 7807 ProblemDetails with a `reason` extension (`ProblemResults`).
- **DTOs:** entities never cross the wire. Handlers return Application DTO records.
- **Caller context:** any module that needs "who is calling / may they do this" depends on `IUserContext` (Shared.Kernel.Security), never on Identity's projects or `HttpContext` directly.
- **External systems (Quickbase, GCIP JWKS, …):** Application interface, Infrastructure implementation using `IHttpClientFactory`. Never called from a controller.
- **Persistence:** one `DbContext` per module, own Postgres schema, own `__ef_migrations_history` table (`UseModulePostgres`). Status enums are `text` + `HasConversion<string>()` + a named CHECK constraint.
- **Audit:** stage rows with `IAuditLog<TModule>`; they commit in the module's own transaction. `AuditDbContext` owns `audit.audit_logs`; module contexts map it via `MapAuditLogs()` (excluded from their migrations).
- **C#:** primary constructors, file-scoped namespaces, a `GlobalUsings.cs` per project, pattern matching, collection expressions. `TimeProvider` for time, `IOptions<T>` for config (raw `IConfiguration` only in composition roots).

## Hosting Pipeline (`Composition/ScrapGoHostingExtensions.cs`)

The host-level setup ported from identity-platform's `Program.cs`, in pipeline order:

1. Exception handler (RFC 7807 ProblemDetails; `UnauthorizedAccessException` → 403)
2. Secure headers (`nosniff`, `no-referrer`, a deny-all CSP except on `/swagger`, HSTS outside Development)
3. Swagger UI at `/swagger` when `Swagger:Enabled` (on in Development; off by default in Cloud Run)
4. Routing, CORS allow-list (no HTTPS redirection: Cloud Run terminates TLS at its edge and the container only listens on HTTP)
5. Authentication, the Identity gate (disabled user), authorization
6. `/healthz` (liveness, no dependencies; Cloud Run's probes) and `/healthz/ready` (Postgres checks for every module DbContext), then controllers

Not ported yet, because their modules or Redis aren't migrated: rate limiting, the audit export job, and the invitations, join-request, member-admin, platform-role, audit-log and enterprise-SSO endpoints.

The admin-portal API surface (user listing, role listing/read-back, role assignment, user status) is also not migrated; see [`ADMIN-API-GAPS.md`](ADMIN-API-GAPS.md) for the full list and implementation order.

## Running Locally (against Cloud SQL, no local database)

1. `gcloud auth login` and `gcloud auth application-default login`.
2. Start the Cloud SQL Auth Proxy on port 5434: `cloud-sql-proxy <project>:<region>:<instance> --port 5434`.
3. The connection string lives in **`dotnet user-secrets`** (`UserSecretsId` `scrapgo-core-api`), never in a committed file:
   `dotnet user-secrets set "ConnectionStrings:Default" "Host=127.0.0.1;Port=5434;Database=…;Username=…;Password=…;SSL Mode=Disable" --project src/ScrapGo.Core.Api`
4. `dotnet run --project src/ScrapGo.Core.Api` → http://localhost:5141/swagger. `appsettings.Development.json` holds only non-secret values (GCIP project `wrigley-cloud-prod`, CORS for `http://localhost:3000`, Swagger on).
5. `src/ScrapGo.Core.Api/ScrapGo.Core.Api.http` has ready-made requests. Paste a GCIP ID token into `@token`.

**Secrets never go in `appsettings*.json`, `.env.example` or tfvars examples.** `.gitignore` excludes `.env*` (except `.env.example`), `*.tfvars`, Terraform state and `appsettings.*.local.json`. For `docker run --env-file`, copy `.env.example` to `.env.local`.

## Deploying (GCP)

- `infra/terraform/`: VPC, Cloud SQL (private IP for Cloud Run, plus a proxy-only public IP for developers), Artifact Registry, Secret Manager, the Cloud Run service with its runtime service account, and the Cloud Build trigger, all named `scrapgo-core-api-<env>`. See `infra/terraform/README.md` for bootstrap, proxy access, the Quickbase token and migrations.
- `cloudbuild.yaml` (build context `backend/`): restore, build, test (Testcontainers via the Docker socket), image, push to Artifact Registry, `gcloud run deploy`. It is triggered only by pushes that touch `backend/`.
- `Dockerfile`: a multi-stage .NET 10 build running as a non-root user on port 8080.

## Common Commands

```bash
dotnet build ScrapGo.Core.slnx
dotnet test ScrapGo.Core.slnx          # needs Docker (Testcontainers)

# Migrations: audit schema first, then modules
dotnet ef migrations add <Name> --project src/Modules/Identity/ScrapGo.Core.Modules.Identity.Infrastructure --context IdentityDbContext --output-dir Persistence/Migrations
dotnet ef database update --project src/Shared/ScrapGo.Core.Shared.Infrastructure --context AuditDbContext --connection "<conn>"
dotnet ef database update --project src/Modules/Identity/ScrapGo.Core.Modules.Identity.Infrastructure --context IdentityDbContext --connection "<conn>"
dotnet ef database update --project src/Modules/QuickbaseEngine/ScrapGo.Core.Modules.QuickbaseEngine.Infrastructure --context QuickbaseDbContext --connection "<conn>"
dotnet ef migrations add <Name> --project src/Modules/QuickbaseEngine/ScrapGo.Core.Modules.QuickbaseEngine.Infrastructure --context QuickbaseDbContext --output-dir Persistence/Migrations
```

Required configuration: `ConnectionStrings__Default`, `Gcip__ProjectId`. Required on first Quickbase call: `Quickbase__RealmHostname`, `Quickbase__UserToken`. Optional: `Quickbase__QueryCache__Ttl`, `Quickbase__QueryCache__ServeStaleOnError`, `INTERNAL_HD_ALLOWLIST`, `Identity__RequireMfaForExternalUsers` (default `false`), `Invitations__Lifetime` (default `00:15:00`), `Cors__AllowedOrigins__0..n`, `Swagger__Enabled`, `PORT`.
