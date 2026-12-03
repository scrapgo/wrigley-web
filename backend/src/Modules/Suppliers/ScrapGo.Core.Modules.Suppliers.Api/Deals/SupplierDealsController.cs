using System.Diagnostics;
using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using ScrapGo.Core.Modules.Suppliers.Api.Suppliers;
using ScrapGo.Core.Modules.Suppliers.Application.Deals;
using ScrapGo.Core.Modules.Suppliers.Application.Suppliers;
using ScrapGo.Core.Shared.Infrastructure.Web;
using ScrapGo.Core.Shared.Kernel.Quickbase;

namespace ScrapGo.Core.Modules.Suppliers.Api.Deals;

/// <summary>
/// Deal Opportunities: internal users can list deals; scoped users can submit them.
/// </summary>
[ApiController]
[Route("api/suppliers")]
[Produces("application/json")]
public sealed class SupplierDealsController(
    DealService deals,
    DealSubmissionService submissions,
    ILogger<SupplierDealsController> logger) : ControllerBase
{
    private static readonly IReadOnlySet<string> AllowedSortFields = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "RecordId", "DealId", "DateCreated", "Status", "TargetPrice", "SupplierAccount"
    };

    /// <summary>Lists deal opportunities across suppliers for internal users.</summary>
    [HttpGet("deals")]
    [RequirePermission(SupplierPermissions.ViewAll)]
    [EndpointSummary("List deal opportunities")]
    [EndpointDescription(
        "Returns a paginated list of Deal Opportunity records. " +
        "Internal users with `suppliers.view_all` can view opportunities across suppliers. " +
        "Supports filtering by status, supplier, and date range, with sorting and pagination.")]
    [ProducesResponseType<DealListResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status502BadGateway)]
    public async Task<IActionResult> List(
        [FromQuery] string[]? status,
        [FromQuery] int? supplierId,
        [FromQuery] string? dateFrom,
        [FromQuery] string? dateTo,
        [FromQuery] string? search,
        [FromQuery] string? since,
        [FromQuery] int skip = 0,
        [FromQuery] int top = 50,
        [FromQuery] string? sortBy = null,
        [FromQuery] string? sortDir = null,
        CancellationToken cancellationToken = default)
    {
        if (top is < 1 or > 1000 || skip < 0)
        {
            return SupplierProblems.For(
                SupplierOutcome.InvalidQuery,
                "skip must be 0 or more and top must be between 1 and 1000.");
        }

        if (!string.IsNullOrWhiteSpace(sortBy) && !AllowedSortFields.Contains(sortBy))
        {
            var problem = ProblemResults.Create(
                StatusCodes.Status400BadRequest,
                "Invalid sort field",
                $"The sort field '{sortBy}' is not valid. Allowed values: {string.Join(", ", AllowedSortFields.OrderBy(x => x))}.",
                "invalid_sort_field");
            return problem.ToActionResult();
        }

        if (!string.IsNullOrWhiteSpace(sortDir)
            && !sortDir.Equals("asc", StringComparison.OrdinalIgnoreCase)
            && !sortDir.Equals("desc", StringComparison.OrdinalIgnoreCase))
        {
            return SupplierProblems.For(SupplierOutcome.InvalidQuery, "sortDir must be 'asc' or 'desc'.");
        }

        DateOnly? from = null;
        if (!string.IsNullOrWhiteSpace(dateFrom))
        {
            if (!DateOnly.TryParseExact(dateFrom, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedFrom))
            {
                return SupplierProblems.For(SupplierOutcome.InvalidQuery, "dateFrom must be a date in yyyy-MM-dd format.");
            }
            from = parsedFrom;
        }

        DateOnly? to = null;
        if (!string.IsNullOrWhiteSpace(dateTo))
        {
            if (!DateOnly.TryParseExact(dateTo, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedTo))
            {
                return SupplierProblems.For(SupplierOutcome.InvalidQuery, "dateTo must be a date in yyyy-MM-dd format.");
            }
            to = parsedTo;
        }

        if (from.HasValue && to.HasValue && from.Value > to.Value)
        {
            return SupplierProblems.For(SupplierOutcome.InvalidQuery, "dateFrom must be on or before dateTo.");
        }

        DateTime? sinceParsed = null;
        if (!string.IsNullOrWhiteSpace(since))
        {
            if (!DateTime.TryParse(since, out var parsed))
            {
                var problem = ProblemResults.Create(
                    StatusCodes.Status400BadRequest,
                    "Invalid since parameter",
                    "The 'since' parameter must be a valid ISO 8601 timestamp (e.g., 2026-01-15T10:30:00Z).",
                    "invalid_since_format");
                return problem.ToActionResult();
            }
            sinceParsed = parsed;
        }

        Sourced<DealPage> result;
        try
        {
            result = await deals.ListAsync(
                status?.Length > 0 ? status : null,
                supplierId,
                from,
                to,
                search,
                sinceParsed,
                skip,
                top,
                sortBy,
                sortDir,
                cancellationToken);
        }
        catch (DealSourceUnavailableException ex)
        {
            logger.LogWarning(ex, "Deal opportunities could not be read from the Quickbase source.");
            return SupplierProblems.For(SupplierOutcome.SourceUnavailable);
        }

        var response = new DealListResponse(
            result.Value.Items,
            result.Value.TotalRecords,
            skip,
            top,
            result.Freshness);

        return Ok(response);
    }

    /// <summary>Lists opportunities for one supplier within the caller's supplier scope.</summary>
    [HttpGet("{recordId:int}/deals")]
    [RequirePermission(SupplierPermissions.ViewAll, SupplierPermissions.ViewOwn)]
    [EndpointSummary("List a supplier's deal opportunities")]
    [ProducesResponseType<SupplierDealListResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status502BadGateway)]
    public async Task<IActionResult> ListForSupplier(
        int recordId,
        [FromQuery] int skip = 0,
        [FromQuery] int top = 50,
        CancellationToken cancellationToken = default)
    {
        if (top is < 1 or > 1000 || skip < 0)
        {
            return SupplierProblems.For(
                SupplierOutcome.InvalidQuery,
                "skip must be 0 or more and top must be between 1 and 1000.");
        }

        Sourced<DealPage>? result;
        try
        {
            result = await deals.ListForSupplierAsync(recordId, skip, top, cancellationToken);
        }
        catch (DealSourceUnavailableException ex)
        {
            logger.LogWarning(ex, "Deal opportunities for supplier {SupplierRecordId} could not be read from Quickbase.", recordId);
            return SupplierProblems.For(SupplierOutcome.SourceUnavailable);
        }

        if (result is null)
        {
            return SupplierProblems.For(SupplierOutcome.NotFound);
        }

        var response = new SupplierDealListResponse(
            result.Value.Items.Select(item => new SupplierDealListItemDto(
                item.RecordId,
                item.DealId,
                item.SupplierAccount,
                item.MaterialType,
                item.Quantity,
                item.Measurement,
                item.Preparation,
                item.Availability,
                item.TargetPrice,
                item.Status,
                item.DateCreated)).ToArray(),
            result.Value.TotalRecords,
            skip,
            top,
            result.Freshness);

        return Ok(response);
    }

    /// <summary>Submits a deal for the supplier; 201 with the new deal.</summary>
    [HttpPost("{recordId:int}/deals")]
    [RequirePermission(SupplierPermissions.SubmitDeal)]
    [Consumes("application/json")]
    [EndpointSummary("Submit a deal (Quickbase Deal Opportunity) for the supplier")]
    [EndpointDescription(
        "Creates one Deal Opportunity linked to the supplier (field 34) and its Deal Inventory line (for Good Deal scoring). " +
        "Codes come from `GET /api/suppliers/deals/options`. Send `quantity` + `unit`, or the typed `quantityText` (\"20 NT\", \"40,000 lbs\"); " +
        "`askingPrice` + `askingPriceUnit`, or `askingPriceText` (\"$195/NT\").\n\n" +
        "Send an `Idempotency-Key` (a UUID per submit): repeating it returns the first response instead of creating another deal " +
        "(409 `submission_in_progress` while the first is still running).\n\n" +
        "400: field errors keyed by property name. 404: the supplier isn't in your scope. " +
        "502 `quickbase_write_failed`: Quickbase refused or failed; quote `correlationId` to support.")]
    [ProducesResponseType<SubmitDealResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status502BadGateway)]
    public async Task<IActionResult> Submit(
        int recordId,
        [FromBody] SubmitDealRequest request,
        [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
        CancellationToken cancellationToken)
    {
        var result = await submissions.SubmitAsync(recordId, request, idempotencyKey, cancellationToken);

        return result switch
        {
            { Outcome: DealSubmissionOutcome.Created or DealSubmissionOutcome.Replayed, Deal: { } deal } =>
                Created($"/api/suppliers/{recordId}/deals/{deal.DealRecordId}", deal),
            { Outcome: DealSubmissionOutcome.Invalid, Errors: { } errors } => ValidationProblem(
                new ValidationProblemDetails(errors.ToDictionary(e => e.Key, e => e.Value))
                {
                    Title = "The deal has errors",
                    Status = StatusCodes.Status400BadRequest,
                    Extensions = { [ProblemResults.ReasonKey] = "invalid_deal" },
                }),
            { Outcome: DealSubmissionOutcome.Forbidden } => SupplierProblems.For(SupplierOutcome.Forbidden),
            { Outcome: DealSubmissionOutcome.NotFound } => SupplierProblems.For(SupplierOutcome.NotFound),
            { Outcome: DealSubmissionOutcome.InProgress } => ProblemResults.Create(
                StatusCodes.Status409Conflict,
                "Submission in progress",
                "A submit with this Idempotency-Key is still running. Wait a moment, then retry with the same key.",
                "submission_in_progress").ToActionResult(),
            _ => WriteFailed(),
        };
    }

    /// <summary>The Submit a Deal form's dropdowns: material types, packagings and units, as codes and labels, in order.</summary>
    [HttpGet("deals/options")]
    [ProducesResponseType<DealFormOptionsDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    public IActionResult GetOptions() => Ok(submissions.GetFormOptions());

    private IActionResult WriteFailed()
    {
        var problem = ProblemResults.Create(
            StatusCodes.Status502BadGateway,
            "The deal couldn't be submitted",
            "We couldn't save your deal just now. Please try again in a few minutes; if it keeps failing, contact ScrapGo with the correlation id.",
            "quickbase_write_failed");
        problem.Extensions["correlationId"] = Activity.Current?.TraceId.ToString() ?? HttpContext.TraceIdentifier;
        return problem.ToActionResult();
    }
}

/// <summary>Response for the list deals endpoint.</summary>
public sealed record DealListResponse(
    IReadOnlyList<DealListItemDto> Items,
    int TotalRecords,
    int Skip,
    int Top,
    ScrapGo.Core.Modules.Suppliers.Application.Suppliers.DataFreshness Freshness);

/// <summary>Supplier-visible deal opportunities; excludes internal notes and agent scoring.</summary>
public sealed record SupplierDealListItemDto(
    int RecordId,
    string? DealId,
    string? SupplierAccount,
    string? MaterialType,
    decimal? Quantity,
    string? Measurement,
    string? Preparation,
    string? Availability,
    decimal? TargetPrice,
    string? Status,
    DateTimeOffset? DateCreated);

public sealed record SupplierDealListResponse(
    IReadOnlyList<SupplierDealListItemDto> Items,
    int TotalRecords,
    int Skip,
    int Top,
    ScrapGo.Core.Modules.Suppliers.Application.Suppliers.DataFreshness Freshness);
