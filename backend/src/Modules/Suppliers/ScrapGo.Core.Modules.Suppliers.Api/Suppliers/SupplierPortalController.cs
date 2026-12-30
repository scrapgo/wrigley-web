using Microsoft.AspNetCore.Mvc;
using ScrapGo.Core.Modules.Suppliers.Application.Suppliers;

namespace ScrapGo.Core.Modules.Suppliers.Api.Suppliers;

[ApiController]
[RequirePermission(SupplierPermissions.ViewAll, SupplierPermissions.ViewOwn)]
[Route("api/suppliers/portal")]
[Produces("application/json")]
public sealed class SupplierPortalController(SupplierService suppliers) : ControllerBase
{
    [HttpGet("{recordId:int}")]
    [ProducesResponseType<SupplierPortalResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status502BadGateway)]
    public async Task<IActionResult> Get(int recordId, CancellationToken cancellationToken)
    {
        var result = await suppliers.GetAsync(recordId, cancellationToken);
        if (result is not { Outcome: SupplierOutcome.Success, Supplier: { } response })
        {
            return SupplierProblems.For(result.Outcome);
        }

        var supplier = response.Supplier;
        return Ok(new SupplierPortalResponse(
            new SupplierPortalDto(
                supplier.RecordId,
                supplier.Account,
                supplier.StreetAddress,
                supplier.City,
                supplier.State,
                supplier.ZipCode,
                supplier.PaymentTerms,
                supplier.LeadAssignedTo is { } rep
                    ? new SupplierPortalRepDto(rep.Email, rep.Name)
                    : null),
            response.Freshness));
    }

    [HttpGet("{recordId:int}/linked-its-dispatch-records")]
    [ProducesResponseType<SupplierPortalDispatchRecordsResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status502BadGateway)]
    public async Task<IActionResult> GetLinkedDispatchRecords(
        int recordId,
        [FromQuery(Name = "status")] string[]? status,
        CancellationToken cancellationToken)
    {
        var result = await suppliers.GetDispatchRecordsAsync(recordId, status, cancellationToken);
        if (result is not { Outcome: SupplierOutcome.Success, DispatchRecords: { } records })
        {
            return SupplierProblems.For(result.Outcome);
        }

        var dispatchRecords = records.DispatchRecords
            .Select(record => new SupplierPortalDispatchRecordDto(
                record.RecordId,
                record.LoadNumber,
                record.Consumer,
                record.Material,
                record.Weight,
                record.ShipDate,
                record.DeliveryDate,
                record.Status,
                record.ScaleTicketNumber,
                record.ShipperPoNumbers,
                record.EquipmentType,
                record.PaymentAmount,
                record.PaymentDate,
                record.PaymentStatus))
            .ToArray();

        return Ok(new SupplierPortalDispatchRecordsResponse(
            records.SupplierRecordId,
            dispatchRecords,
            records.Freshness));
    }
}
