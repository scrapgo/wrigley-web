# Submit a Deal (Supplier Portal → Quickbase Deal Opportunity)

`POST /api/suppliers/{recordId}/deals` creates one **Deal Opportunity** record (`br8c2fswd`) linked to the supplier (field 34). It also creates one **Deal Inventory** line (`bscpxjrw3`), which Good Deal scoring (field 59) reads.

## Access

- **Supplier:** the supplier is the route's `{recordId}`, checked against the caller's supplier scope. A record outside the scope is 404 `supplier_not_found`, and Quickbase isn't called. A `supplierId` in the body is ignored.
- **Permission:** `deals.submit`, under the toggleable feature `supplier_deals`. It is granted to `user` (external, for linked suppliers), `scrapgo_user` and `site_admin`.
- **Token:** the Quickbase token stays server-side (`Quickbase__UserToken`, Secret Manager).

## Request

```bash
curl -X POST "https://wrigley-cloud-prod.web.app/api/suppliers/17511/deals" \
  -H "Authorization: Bearer $GCIP_ID_TOKEN" \
  -H "Content-Type: application/json" \
  -H "Idempotency-Key: 6f1c2a52-3b0e-4f43-9a51-2d1f4a8c7e10" \
  -d '{
    "materialType": "CRUSHED_CARS_NO_MOTORS",
    "quantity": 20,
    "unit": "NT",
    "quantityText": "20 NT",
    "packaging": "CRUSHED_FLATTENED",
    "readyToShipBy": "2026-12-15",
    "askingPrice": 195.00,
    "askingPriceUnit": "NT",
    "notes": "Gate code 4411, forklift on site"
  }'
```

`201 Created`, with `Location: /api/suppliers/17511/deals/1234`:

```json
{
  "dealRecordId": 1234,
  "dealId": "1st Class Auto Salvage-Crushed Cars WITHOUT Motors-12-02-2026",
  "supplierAccount": "1st Class Auto Salvage",
  "status": "Deal Uploaded",
  "agentStatus": "Good Deal",
  "inventoryLineCreated": true,
  "message": "Thanks! Your deal was submitted. We'll get you an offer shortly."
}
```

- **Codes:** the codes and labels for the form's dropdowns, in order, come from `GET /api/suppliers/deals/options`. An entry with `available: false` (today only Cast Iron Motors) can't be submitted yet.
- **Current form:**
  - The form's single free-text box can send `quantityText` alone (`"20 NT"`, `"20nt"`, `"40,000 lbs"`, `"40000 pounds"`, `"15 pcs"`, `"12 pieces"`, `"18 GT"`, `"10 metric tons"`).
  - It can send `askingPriceText` (`"$195/NT"`, `"195 per ton"`, `"$0.12/lb"`) in place of `askingPrice` and `askingPriceUnit`.
  - `DealQuantityParser` reads both. Text it can't read for certain is a 400, never a guess.
  - When both the numbers and the text are sent, the numbers are used and the text is kept for the audit block only.
- **Idempotency-Key** (optional; 1–100 letters, digits, `-` or `_`; a UUID per submit):
  - The same key for the same supplier within 24 hours returns the first response without writing again.
  - While the first submit is still running, it is 409 `submission_in_progress`.
  - A failed submit frees the key.

## Errors

| Status | `reason` | When |
|---|---|---|
| 400 | `invalid_deal` | Field errors in `errors`, keyed by property: `materialType`, `materialTypeOther`, `quantity`, `unit`, `quantityText`, `packaging`, `readyToShipBy` (today or later, America/Chicago), `askingPrice`, `askingPriceText`, `notes` (max 4,000 characters), `Idempotency-Key` |
| 403 | `missing_permission` | No `deals.submit` |
| 404 | `supplier_not_found` | The supplier isn't in the caller's scope |
| 409 | `submission_in_progress` | The same Idempotency-Key is still being written |
| 502 | `quickbase_write_failed` | Quickbase refused the deal, reported a line error, or kept failing. Includes `correlationId` (the trace id in the logs); Quickbase's own message is logged but never returned |

## Field mapping

The field ids below were checked against the live schema on 2026-12-02 with `quickbase-fields --table br8c2fswd` (see *Mapping a table*).

**Deal Opportunity (`br8c2fswd`)**

| FID | Label | Type | Written value |
|---|---|---|---|
| 34 | Related Supplier | numeric | the route's supplier Record ID |
| 22 | Material Type | multitext (allowNewChoices off) | `["<mapped choice>"]` (always an array) |
| 25 | Quantity | numeric | quantity |
| 23 | Measurement | text-multiple-choice | `NT`, `GT`, `MT`, `LBS`, `Pieces` |
| 24 | Preparation | multitext (choices from `bqrcjbwma` field 7) | `["<mapped choice>"]` (always an array) |
| 9 | Availability | text | `Ready to ship by MM/DD/YYYY` |
| 31 | Target Price | currency | asking price, when given |
| 17 | Deal opportunity Summary | text | `Portal: Crushed Cars w/o Motors · 20 NT · Crushed / Flattened · ready 12/15/2026 · ask $195.00/NT` |
| 16 | Deal opportunity Description | text, append-only | Other material, then notes, then `--- Submitted via Supplier Portal ---`: the raw quantity and price text, the price unit, the UTC time, the portal user (GCIP uid) and the idempotency key |
| 30 | Status | text-multiple-choice | `Deal Uploaded` (`DefaultStatus`) |
| 7, 13 | Assigned To, Date Assigned | user, timestamp | only with `AutoAssignFromSupplier`: the supplier's Lead Assigned To (Suppliers field 74), and now |

- **Never written:** 51 (Supplier - Record ID#), 35, 36 and every other lookup, formula or summary field, nor 1–5. The supplier link is 34; the lookups fill from it. `DealOpportunityFields.Writable` is an allow-list, so a row with any other field is refused before it is sent.
- **Returned:** 3, 62, 35, 59, 56 and 30.

**Deal Inventory (`bscpxjrw3`)**

| FID | Label | Written value |
|---|---|---|
| 11 | Related Deal | the new deal's Record ID |
| 7 | Weight | quantity |
| 8 | Unit of Measure | `NT`, `GT`, `MT`, `LBS`, `Pieces` |

- **Field 9 ("Weight (formula to lbs)")** is a formula, so Quickbase works out the pounds.
- **Field 15 (Related Supplier)** isn't written, so the line doesn't show in the supplier's Materials Pricing tab.
- **If this insert fails,** the deal stands. The response has `inventoryLineCreated: false` and a warning is logged with the deal id; scoring then shows "No Quantity Entered".

**Code → Quickbase choice.** These maps are in `appsettings.json` under `SupplierPortal:Deals`, and a startup check validates them.

| Code | Label | Material Type (22) |
|---|---|---|
| `CRUSHED_CARS_NO_MOTORS` | Crushed Cars w/o Motors | Crushed Cars WITHOUT Motors |
| `CRUSHED_CARS_WITH_MOTORS` | Crushed Cars w/ Motors | Crushed Cars WITH Motors |
| `AL_RADIATORS` | Aluminum Radiators | Radiators |
| `AUTO_BATTERIES` | Auto Batteries | Batteries |
| `HARNESS_WIRE` | Harness Wire | CAR HARNESS WIRE |
| `AL_MOTORS` | All Al Motors | Aluminum motors |
| `CAST_IRON_MOTORS` | Cast Iron Motors | **not mapped** (Fe Engine Blocks or Mixed Engines? Refused with a field error until decided) |
| `OTHER` | Other | `_other`; `materialTypeOther` is required and goes at the top of 16 |

| Code | Label | Preparation (24) |
|---|---|---|
| `CRUSHED_FLATTENED` | Crushed / Flattened | Crushed / Flattened |
| `LOOSE` | Loose | Loose |
| `BALED` | Baled | **Bales** (no "Baled" choice exists; nearest real one, to confirm) |
| `WRAPPED_PALLETIZED` | Wrapped / Palletized | Wrapped / Palletized |
| `BOXED` | Boxed | Boxed |

The other Preparation choices are Logged, Loose or Baled, Loose or Logged, Loose or Palletized, and Unprepared.

## Configuration

`appsettings.json` contains no secrets. Override any value per environment (e.g. `SupplierPortal__Deals__DefaultStatus`).

```json
{
  "Quickbase": {
    "RealmHostname": "<realm>.quickbase.com",
    "UserToken": "<from Secret Manager / user-secrets, never committed>",
    "UserAgent": "ScrapGo.Core.Api",
    "Write": { "MaxAttempts": 3, "RetryBaseDelay": "00:00:01", "MaxRetryAfter": "00:00:30", "Timeout": "00:00:15", "IdempotencyRetention": "1.00:00:00" }
  },
  "SupplierPortal": {
    "Deals": {
      "DealTableId": "br8c2fswd",
      "InventoryTableId": "bscpxjrw3",
      "DefaultStatus": "Deal Uploaded",
      "CreateInventoryLine": true,
      "AutoAssignFromSupplier": false,
      "BusinessTimeZone": "America/Chicago",
      "MaterialTypes": [ { "Code": "CRUSHED_CARS_NO_MOTORS", "Label": "Crushed Cars w/o Motors", "Quickbase": "Crushed Cars WITHOUT Motors" } ],
      "Packagings": [ { "Code": "CRUSHED_FLATTENED", "Label": "Crushed / Flattened", "Quickbase": "Crushed / Flattened" } ],
      "Units": [ { "Code": "NT", "Label": "NT", "Quickbase": "NT", "Aliases": [ "ton", "tons", "net tons" ] } ]
    }
  }
}
```

## How a write is retried (`QuickbaseRecordWriter`)

The write client's HTTP pipeline never retries, because an insert isn't idempotent. The writer decides:

- **2xx:** a success only if `createdRecordIds` is filled and `lineErrors` is empty. Quickbase reports a bad choice as a 2xx/207 line error.
- **429:** retried after `Retry-After` (capped at 30 s), or with exponential backoff and jitter. 3 attempts in all.
- **5xx or no response:** first, the deal table is queried for the key written into field 16 (`{34.EX.'id'}AND{16.CT.'key'}`). A found deal is the result; otherwise the insert is retried. If the check itself fails, nothing is retried.
- **400, 401 or 403:** fails at once and is logged as an error (a mapping bug or a token problem).

The deal always carries a key: the client's `Idempotency-Key`, or a server one (`srv-…`).

## Mapping a table

A read-only operator command prints a table's fields, types, modes, flags and choices, or one field's distinct values. It never prints the token.

```bash
dotnet run --project src/ScrapGo.Core.Api -- quickbase-fields --table br8c2fswd
dotnet run --project src/ScrapGo.Core.Api -- quickbase-fields --table br8c2fswd --field 24
dotnet run --project src/ScrapGo.Core.Api -- quickbase-fields --table bqrcjbwma --values 7
```

## Deploying

Two migrations come with this feature. Apply them before the new API revision serves traffic:

- `quickbase.record_writes` (QuickbaseEngine `RecordWrites`): the idempotency keys.
- The `deals.submit` permission and the `supplier_deals` feature (Identity `SupplierDealsPermission`).

```bash
dotnet ef database update --project src/Modules/QuickbaseEngine/ScrapGo.Core.Modules.QuickbaseEngine.Infrastructure --context QuickbaseDbContext --connection "<conn>"
dotnet ef database update --project src/Modules/Identity/ScrapGo.Core.Modules.Identity.Infrastructure --context IdentityDbContext --connection "<conn>"
```

## Open items

1. **Cast Iron Motors** has no exact Material Type choice. Should it map to `Fe Engine Blocks` or `Mixed Engines`? Until then it is refused with a field error. Set `SupplierPortal:Deals:MaterialTypes[CAST_IRON_MOTORS].Quickbase` to decide.
2. **Baled → `Bales`:** there is no "Baled" Preparation choice. Is "Bales" right? The other packagings match exactly.
3. **Asking price → field 31 Target Price.** Or should it be field 12, Current Price?
4. **Ready to Ship By → field 9 Availability (text).** Or should it be field 19, Forecasted Close Date (date)?
5. **Default Status:** "Deal Uploaded" (an existing choice). Other choices are Assigned to AM, Deal Qualified, Need Freight and Price, Need Price and Need Freight.
6. **Portal user in field 16:** this is the GCIP uid, because `IUserContext` has no email. Should email be added?
7. **Auto-assign** (`AutoAssignFromSupplier`) is off. Turning it on copies Lead Assigned To into field 7; the Deal already shows it through lookup 36.
