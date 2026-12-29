using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace ScrapGo.Core.Modules.Suppliers.Api.Suppliers;

/// <summary>
/// Creates and edits suppliers in Quickbase (Suppliers table <c>bqrcgnatz</c>).
/// </summary>
[ApiController]
[Route("api/suppliers")]
[Produces("application/json")]
public sealed class SupplierWritesController(SupplierWriteService writes) : ControllerBase
{
    private const string BodyRules =
        "Send the fields as read from `GET /api/suppliers/{recordId}`: fields Quickbase works out " +
        "(formulas, lookups, summaries) and unknown properties are ignored. Dropdowns take their exact " +
        "Quickbase text (case-insensitive); users are written by `id`.";

    /// <summary>Creates a supplier; 201 with the supplier as Quickbase now holds it.</summary>
    [HttpPost]
    [RequirePermission(SupplierPermissions.EditAll)]
    [Consumes("application/json")]
    [EndpointSummary("Create a supplier")]
    [EndpointDescription(
        "Creates one Suppliers record. `account` is required; null and omitted values aren't written (Quickbase defaults apply). " +
        BodyRules + "\n\n" +
        "Send an `Idempotency-Key` (a UUID per create): repeating it returns the first response instead of creating another " +
        "supplier (409 `submission_in_progress` while the first is still running).\n\n" +
        "Needs `suppliers.edit_all`. 400: field errors keyed by JSON path. " +
        "502 `quickbase_write_failed`: Quickbase refused or failed; quote `correlationId` to support. " +
        "`supplier` is null when the new record couldn't be re-read (it was still created).")]
    [ProducesResponseType<SupplierSavedResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status502BadGateway)]
    public async Task<IActionResult> Create(
        [FromBody] SaveSupplierRequest? request,
        [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
        CancellationToken cancellationToken)
    {
        var result = await writes.CreateAsync(request, idempotencyKey, cancellationToken);
        return result switch
        {
            { Outcome: SupplierWriteOutcome.Created or SupplierWriteOutcome.Replayed, Saved: { } saved } =>
                Created($"/api/suppliers/{saved.RecordId}", saved),
            _ => WriteProblem(result.Outcome, result.Errors, "The supplier couldn't be created"),
        };
    }

    /// <summary>Updates a supplier; 200 with the supplier as Quickbase now holds it.</summary>
    [HttpPut("{recordId:int}")]
    [RequirePermission(SupplierPermissions.EditAll, SupplierPermissions.EditOwn)]
    [Consumes("application/json")]
    [EndpointSummary("Update a supplier")]
    [EndpointDescription(
        "The top-level fields (`account`, address, `paymentTerms`, `leadAssignedTo`, `deadFreight`) are always replaced " +
        "(`account` is required). Each group (`profile`, `address`, `lead`, `relatedContact`, `settlement`, `targetPricing`, " +
        "`callProspectStatus`, `yardCapabilities`, `targetPricingProgressRail`) left out or null is left unchanged; a group " +
        "sent replaces every field it lists, and a null field clears it (checkboxes uncheck). " + BodyRules + "\n\n" +
        "Needs `suppliers.edit_all`, or `suppliers.edit_own` for a linked supplier. The last write wins. " +
        "404: no such supplier, or not in your scope. 502 `quickbase_write_failed`: quote `correlationId` to support.")]
    [ProducesResponseType<SupplierSavedResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status502BadGateway)]
    public async Task<IActionResult> Update(int recordId, [FromBody] SaveSupplierRequest? request, CancellationToken cancellationToken)
    {
        var result = await writes.UpdateAsync(recordId, request, cancellationToken);
        return result is { Outcome: SupplierWriteOutcome.Updated, Saved: { } saved }
            ? Ok(saved)
            : WriteProblem(result.Outcome, result.Errors, "The supplier couldn't be saved");
    }

    /// <summary>Updates the supplier's Target Pricing — Progress Rail; 200 with it as Quickbase now holds it.</summary>
    [HttpPut("{recordId:int}/target-pricing-progress-rail")]
    [RequirePermission(SupplierPermissions.EditAll, SupplierPermissions.EditOwn)]
    [Consumes("application/json")]
    [EndpointSummary("Update a supplier's Target Pricing — Progress Rail")]
    [EndpointDescription(
        "Replaces `targetOffer` (336), `targetUom` (337: NT, lbs, GT or CWT), `trucksPerWeek` (339), " +
        "`targetFreightPerUom` (340, more than 0) and `targetFreightCost` (341); null clears. The rest of the view is worked " +
        "out by Quickbase and ignored if sent: Target Break Even and Target Consumer Price are formulas; Target Material, the " +
        "prices per unit, Target PO Number and Price Change from Prior are lookups of the Related Target Price " +
        "(set it with `PUT /api/suppliers/{recordId}`, `targetPricing.relatedTargetPrice`). `recordId` comes from the route.\n\n" +
        "Needs `suppliers.edit_all`, or `suppliers.edit_own` for a linked supplier. 404: no such supplier, or not in your scope.")]
    [ProducesResponseType<SupplierTargetPricingProgressRailSavedResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status502BadGateway)]
    public async Task<IActionResult> UpdateTargetPricingProgressRail(
        int recordId, [FromBody] SupplierTargetPricingProgressRailInput? request, CancellationToken cancellationToken)
    {
        var result = await writes.UpdateTargetPricingProgressRailAsync(recordId, request, cancellationToken);
        return result is { Outcome: SupplierWriteOutcome.Updated, Saved: { } saved }
            ? Ok(saved)
            : WriteProblem(result.Outcome, result.Errors, "The target pricing couldn't be saved");
    }

    private IActionResult WriteProblem(SupplierWriteOutcome outcome, IReadOnlyDictionary<string, string[]>? errors, string writeFailedTitle) =>
        outcome switch
        {
            SupplierWriteOutcome.Invalid => ValidationProblem(
                new ValidationProblemDetails((errors ?? new Dictionary<string, string[]>()).ToDictionary(e => e.Key, e => e.Value))
                {
                    Title = "The supplier has errors",
                    Status = StatusCodes.Status400BadRequest,
                    Extensions = { [ProblemResults.ReasonKey] = "invalid_supplier" },
                }),
            SupplierWriteOutcome.Forbidden => ProblemResults.Create(
                StatusCodes.Status403Forbidden,
                "Missing permission",
                $"Requires {SupplierPermissions.EditAll} (or {SupplierPermissions.EditOwn} to edit a linked supplier).",
                "missing_permission").ToActionResult(),
            SupplierWriteOutcome.NotFound => SupplierProblems.For(SupplierOutcome.NotFound),
            SupplierWriteOutcome.SourceUnavailable => SupplierProblems.For(SupplierOutcome.SourceUnavailable),
            SupplierWriteOutcome.InProgress => ProblemResults.Create(
                StatusCodes.Status409Conflict,
                "Submission in progress",
                "A create with this Idempotency-Key is still running. Wait a moment, then retry with the same key.",
                "submission_in_progress").ToActionResult(),
            _ => WriteFailed(writeFailedTitle),
        };

    private IActionResult WriteFailed(string title)
    {
        var problem = ProblemResults.Create(
            StatusCodes.Status502BadGateway,
            title,
            "Quickbase didn't accept the change just now. Please try again in a few minutes; if it keeps failing, contact ScrapGo with the correlation id.",
            "quickbase_write_failed");
        problem.Extensions["correlationId"] = Activity.Current?.TraceId.ToString() ?? HttpContext.TraceIdentifier;
        return problem.ToActionResult();
    }
}
