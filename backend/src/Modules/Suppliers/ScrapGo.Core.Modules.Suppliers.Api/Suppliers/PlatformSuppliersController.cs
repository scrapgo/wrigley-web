using System.ComponentModel;
using Microsoft.AspNetCore.Mvc;

namespace ScrapGo.Core.Modules.Suppliers.Api.Suppliers;

/// <summary>
/// Suppliers (Quickbase table <c>bqrcgnatz</c>), read-only, for holders of
/// <c>suppliers.view_all</c> (every supplier) or <c>suppliers.view_own</c>
/// (only their linked suppliers). A supplier outside the caller's scope is 404
/// <c>supplier_not_found</c>, on the record and on every sub-resource.
/// </summary>
[ApiController]
[RequirePermission(SupplierPermissions.ViewAll, SupplierPermissions.ViewOwn)]
[Route("api/suppliers")]
[Produces("application/json")]
public sealed class PlatformSuppliersController(SupplierService suppliers) : ControllerBase
{
    /// <summary>
    /// Supplier summaries with a name, sorted by name, one page at a time.
    /// <c>search</c> filters by a name substring; <c>top</c> is 1 to 1000 (default 100).
    /// </summary>
    [HttpGet]
    [ProducesResponseType<SupplierListResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status502BadGateway)]
    public async Task<IActionResult> List(
        [FromQuery] string? search,
        [FromQuery] int? skip,
        [FromQuery] int? top,
        CancellationToken cancellationToken)
    {
        var result = await suppliers.ListAsync(new ListSuppliersQuery(search, skip, top), cancellationToken);

        return result is { Outcome: SupplierOutcome.Success, Page: { } page }
            ? Ok(page)
            : SupplierProblems.For(result.Outcome);
    }

    /// <summary>One supplier by its Quickbase Record ID#.</summary>
    [HttpGet("{recordId:int}")]
    [RequirePermission(SupplierPermissions.ViewAll)]
    [ProducesResponseType<SupplierResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status502BadGateway)]
    public async Task<IActionResult> Get(int recordId, CancellationToken cancellationToken)
    {
        var result = await suppliers.GetAsync(recordId, cancellationToken);

        return result is { Outcome: SupplierOutcome.Success, Supplier: { } supplier }
            ? Ok(supplier)
            : SupplierProblems.For(result.Outcome);
    }

    /// <summary>One supplier's Target Pricing — Progress Rail: target material, offer, freight, prices per unit, PO number.</summary>
    [HttpGet("{recordId:int}/target-pricing-progress-rail")]
    [RequirePermission(SupplierPermissions.ViewAll)]
    [ProducesResponseType<SupplierTargetPricingProgressRailResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status502BadGateway)]
    public async Task<IActionResult> GetTargetPricingProgressRail(int recordId, CancellationToken cancellationToken)
    {
        var result = await suppliers.GetTargetPricingProgressRailAsync(recordId, cancellationToken);

        return result is { Outcome: SupplierOutcome.Success, TargetPricingProgressRail: { } pricing }
            ? Ok(pricing)
            : SupplierProblems.For(result.Outcome);
    }

    /// <summary>
    /// The supplier's in-stock items (Quickbase In-Stock Items table). An empty
    /// list when it has none.
    /// </summary>
    [HttpGet("{recordId:int}/in-stock-items")]
    [RequirePermission(SupplierPermissions.ViewAll)]
    [ProducesResponseType<SupplierInStockItemsResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status502BadGateway)]
    public async Task<IActionResult> GetInStockItems(int recordId, CancellationToken cancellationToken)
    {
        var result = await suppliers.GetInStockItemsAsync(recordId, cancellationToken);

        return result is { Outcome: SupplierOutcome.Success, InStockItems: { } items }
            ? Ok(items)
            : SupplierProblems.For(result.Outcome);
    }

    /// <summary>The supplier's contacts (Quickbase Contacts table), main contact first. An empty list when it has none.</summary>
    [HttpGet("{recordId:int}/contacts")]
    [RequirePermission(SupplierPermissions.ViewAll)]
    [ProducesResponseType<SupplierContactsResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status502BadGateway)]
    public async Task<IActionResult> GetContacts(int recordId, CancellationToken cancellationToken)
    {
        var result = await suppliers.GetContactsAsync(recordId, cancellationToken);

        return result is { Outcome: SupplierOutcome.Success, Contacts: { } contacts }
            ? Ok(contacts)
            : SupplierProblems.For(result.Outcome);
    }

    /// <summary>The supplier's call notes history (Quickbase Call Notes table), newest first. An empty list when it has none.</summary>
    [HttpGet("{recordId:int}/call-notes-history")]
    [RequirePermission(SupplierPermissions.ViewAll)]
    [ProducesResponseType<SupplierCallNotesHistoryResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status502BadGateway)]
    public async Task<IActionResult> GetCallNotesHistory(int recordId, CancellationToken cancellationToken)
    {
        var result = await suppliers.GetCallNotesHistoryAsync(recordId, cancellationToken);

        return result is { Outcome: SupplierOutcome.Success, CallNotesHistory: { } history }
            ? Ok(history)
            : SupplierProblems.For(result.Outcome);
    }

    /// <summary>
    /// The ITS dispatch records linked to the supplier (Quickbase ITS Dispatch
    /// Records table), newest ship date first. An empty list when there are none.
    /// <c>status</c> (repeatable, exact text such as <c>Delivered</c>) keeps only those
    /// statuses; without it every status is returned.
    /// </summary>
    [HttpGet("{recordId:int}/linked-its-dispatch-records")]
    [RequirePermission(SupplierPermissions.ViewAll)]
    [EndpointSummary("The supplier's ITS dispatch loads, optionally filtered by status")]
    [EndpointDescription(
        "Every load linked to the supplier (ITS Dispatch field 366), newest ship date first, with every field on the load form. " +
        "An empty list when there are none.\n\n" +
        "`paymentStatus` is derived, because ITS Dispatch records no actual payments: `Paid` when the load is Delivered and its " +
        "Payment Date (572) is today or earlier (America/Chicago), `Scheduled` when it is later, `Unscheduled` when it is empty, " +
        "and `NotApplicable` for any other status (e.g. Pending). `paymentAmount` is field 386.\n\n" +
        "Filter by status with the `status` query parameter, a status's exact text. Repeat it for several (OR-ed):\n\n" +
        "- `GET /api/suppliers/17511/linked-its-dispatch-records`: every status\n" +
        "- `GET /api/suppliers/17511/linked-its-dispatch-records?status=Delivered`: Delivered loads only\n" +
        "- `GET /api/suppliers/17511/linked-its-dispatch-records?status=On%20Route&status=Loading`: On Route or Loading\n\n" +
        "Valid values come from `GET /api/suppliers/linked-its-dispatch-records/status-filters`. " +
        "An unknown value is 400 `invalid_status`.")]
    [ProducesResponseType<SupplierDispatchRecordsResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status502BadGateway)]
    public async Task<IActionResult> GetLinkedDispatchRecords(
        int recordId,
        [FromQuery(Name = "status")]
        [Description("Optional. Pick one or more load statuses (Ctrl/Cmd-click for several). None selected returns every status.")]
        [OpenApiAllowedValues(typeof(DispatchStatusFilterValues))]
        string[]? status,
        CancellationToken cancellationToken)
    {
        var result = await suppliers.GetDispatchRecordsAsync(recordId, status, cancellationToken);

        return result is { Outcome: SupplierOutcome.Success, DispatchRecords: { } records }
            ? Ok(records)
            : SupplierProblems.For(result.Outcome);
    }

    /// <summary>
    /// The supplier Dashboard's stats, from its delivered ITS Dispatch loads: total
    /// paid this year, pending payment, loads in the last 90 days and before, and
    /// the current offer. Zeros and nulls when the supplier has no loads. <c>status</c>
    /// (repeatable, exact text) picks the load statuses counted; Delivered without it.
    /// </summary>
    [HttpGet("{recordId:int}/dashboard-stats")]
    [EndpointSummary("The supplier Dashboard's stats, for loads of the given status (Delivered by default)")]
    [EndpointDescription(
        "Total paid this year, pending payment, load counts and dollar totals for the last 90 days and before, and the current offer, " +
        "worked out from the supplier's ITS Dispatch loads. Zeros and nulls when the supplier has no loads. " +
        "Every dollar total sums Payment Amount (386); paid means a Payment Date (572) from Jan 1 to today, " +
        "pending one after today or empty.\n\n" +
        "Pick the load statuses counted with the `status` query parameter, a status's exact text. Repeat it for several (OR-ed):\n\n" +
        "- `GET /api/suppliers/17511/dashboard-stats`: Delivered loads (the default)\n" +
        "- `GET /api/suppliers/17511/dashboard-stats?status=Completed`: Completed loads\n" +
        "- `GET /api/suppliers/17511/dashboard-stats?status=Delivered&status=Invoiced`: Delivered or Invoiced\n\n" +
        "Valid values come from `GET /api/suppliers/linked-its-dispatch-records/status-filters`. " +
        "An unknown value is 400 `invalid_status`.")]
    [ProducesResponseType<SupplierDashboardStatsDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status502BadGateway)]
    public async Task<IActionResult> GetDashboardStats(
        int recordId,
        [FromQuery(Name = "status")]
        [Description("Optional. Pick one or more load statuses to count (Ctrl/Cmd-click for several). None selected counts Delivered loads.")]
        [OpenApiAllowedValues(typeof(DispatchStatusFilterValues))]
        string[]? status,
        CancellationToken cancellationToken)
    {
        var result = await suppliers.GetDashboardStatsAsync(recordId, status, cancellationToken);

        return result is { Outcome: SupplierOutcome.Success, Stats: { } stats }
            ? Ok(stats)
            : SupplierProblems.For(result.Outcome);
    }

    /// <summary>
    /// The consumers within a radius of the supplier (Consumer Distances tab), nearest
    /// first, filtered, searched, sorted and paged.
    /// </summary>
    [HttpGet("{recordId:int}/consumer-distances")]
    [RequirePermission(SupplierPermissions.ViewAll)]
    [EndpointSummary("The consumers within a radius of the supplier (500 miles by default), nearest first")]
    [EndpointDescription(
        "Every consumer within `radius` miles of the supplier, from the Quickbase Distances table (`brxnbvefa`, field 8 = the supplier), " +
        "nearest first. The radius is straight-line miles (field 66) by default, or road miles (field 30) with `radiusBasis=route`; " +
        "rows whose distance isn't calculated yet are left out. `totalConsumers` counts the whole radius set (the \"N total consumers\" badge), " +
        "`filteredCount` the rows matching the filters.\n\n" +
        "`prices` holds the consumer's Consumer Price Sheet records for the supplier's target material (fields 77, 78, 71, 75), " +
        "newest effective date first; `buyPrice`, `uom`, `effectiveDate` and `po` are the newest one, null without prices.\n\n" +
        "Filters, search, sort and paging run in the API on the cached radius set, so changing them doesn't query Quickbase again. " +
        "An empty list when the supplier has no distance rows; 404 for an unknown supplier. " +
        "A bad value (min above max, unknown `sortBy`, radius outside 1–3000, …) is 400 `invalid_query` naming the parameter.\n\n" +
        "- `GET /api/suppliers/17511/consumer-distances`\n" +
        "- `GET /api/suppliers/17511/consumer-distances?state=AL,FL&hasPrice=true&sortBy=buyPrice&sortDir=desc`\n" +
        "- `GET /api/suppliers/17511/consumer-distances?search=holly`")]
    [ProducesResponseType<ConsumerDistancesResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status502BadGateway)]
    public async Task<IActionResult> GetConsumerDistances(
        int recordId, [FromQuery] ConsumerDistancesRequest request, CancellationToken cancellationToken)
    {
        var result = await suppliers.GetConsumerDistancesAsync(recordId, request.ToQuery(), cancellationToken);

        return result is { Outcome: SupplierOutcome.Success, Distances: { } distances }
            ? Ok(distances)
            : SupplierProblems.For(result.Outcome, result.Error);
    }

    /// <summary>The values the Consumer Distances filters offer (dropdown lists and slider ranges) for the same radius.</summary>
    [HttpGet("{recordId:int}/consumer-distances/filter-options")]
    [RequirePermission(SupplierPermissions.ViewAll)]
    [EndpointSummary("The Consumer Distances filter dropdowns and slider ranges, for the same radius")]
    [EndpointDescription(
        "Distinct states, cities, materials, UOMs and POs (sorted), and the min and max of haversine miles, road miles, buy price " +
        "and effective date, from the same radius set as `GET …/consumer-distances` (the same cached query). " +
        "A range is null when no consumer has a value.")]
    [ProducesResponseType<ConsumerDistanceFilterOptionsDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status502BadGateway)]
    public async Task<IActionResult> GetConsumerDistanceFilterOptions(
        int recordId, [FromQuery] ConsumerDistanceRadiusRequest request, CancellationToken cancellationToken)
    {
        var result = await suppliers.GetConsumerDistanceFilterOptionsAsync(recordId, request.Radius, request.RadiusBasis, cancellationToken);

        return result is { Outcome: SupplierOutcome.Success, Options: { } options }
            ? Ok(options)
            : SupplierProblems.For(result.Outcome, result.Error);
    }

    /// <summary>One supplier's yard capabilities: crusher, baler, scale, loading options and so on (all yes/no).</summary>
    [HttpGet("{recordId:int}/yard-capabilities")]
    [RequirePermission(SupplierPermissions.ViewAll)]
    [ProducesResponseType<SupplierYardCapabilitiesResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status502BadGateway)]
    public async Task<IActionResult> GetYardCapabilities(int recordId, CancellationToken cancellationToken)
    {
        var result = await suppliers.GetYardCapabilitiesAsync(recordId, cancellationToken);

        return result is { Outcome: SupplierOutcome.Success, YardCapabilities: { } capabilities }
            ? Ok(capabilities)
            : SupplierProblems.For(result.Outcome);
    }

    /// <summary>
    /// One supplier's Other Prospect Information (Documents &amp; Other): lead source,
    /// reassignment, office, out of business, and its most recent activity.
    /// </summary>
    [HttpGet("{recordId:int}/other-prospect-information")]
    [RequirePermission(SupplierPermissions.ViewAll)]
    [ProducesResponseType<SupplierOtherProspectInformationResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status502BadGateway)]
    public async Task<IActionResult> GetOtherProspectInformation(int recordId, CancellationToken cancellationToken)
    {
        var result = await suppliers.GetOtherProspectInformationAsync(recordId, cancellationToken);

        return result is { Outcome: SupplierOutcome.Success, OtherProspectInformation: { } information }
            ? Ok(information)
            : SupplierProblems.For(result.Outcome);
    }

    /// <summary>One supplier's call and prospect status: last call result, objection, call back date, notes.</summary>
    [HttpGet("{recordId:int}/call-prospect-status")]
    [RequirePermission(SupplierPermissions.ViewAll)]
    [ProducesResponseType<SupplierCallProspectStatusResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status502BadGateway)]
    public async Task<IActionResult> GetCallProspectStatus(int recordId, CancellationToken cancellationToken)
    {
        var result = await suppliers.GetCallProspectStatusAsync(recordId, cancellationToken);

        return result is { Outcome: SupplierOutcome.Success, CallProspectStatus: { } status }
            ? Ok(status)
            : SupplierProblems.For(result.Outcome);
    }
}
