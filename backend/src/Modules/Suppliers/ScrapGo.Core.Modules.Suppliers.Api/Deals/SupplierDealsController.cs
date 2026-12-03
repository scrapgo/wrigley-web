using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using ScrapGo.Core.Modules.Suppliers.Api.Suppliers;
using ScrapGo.Core.Modules.Suppliers.Application.Deals;

namespace ScrapGo.Core.Modules.Suppliers.Api.Deals;

/// <summary>
/// Submit a Deal: creates a Quickbase Deal Opportunity for a supplier in the caller's
/// scope. The supplier is the route's record id, never the body's.
/// </summary>
[ApiController]
[RequirePermission(SupplierPermissions.SubmitDeal)]
[Route("api/suppliers")]
[Produces("application/json")]
public sealed class SupplierDealsController(DealSubmissionService deals) : ControllerBase
{
    /// <summary>Submits a deal for the supplier; 201 with the new deal.</summary>
    [HttpPost("{recordId:int}/deals")]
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
        var result = await deals.SubmitAsync(recordId, request, idempotencyKey, cancellationToken);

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
    public IActionResult GetOptions() => Ok(deals.GetFormOptions());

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
