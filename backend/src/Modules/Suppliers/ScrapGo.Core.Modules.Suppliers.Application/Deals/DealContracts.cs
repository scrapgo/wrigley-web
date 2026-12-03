namespace ScrapGo.Core.Modules.Suppliers.Application.Deals;

/// <summary>
/// The Submit a Deal form. Codes, not labels (<c>GET /api/suppliers/deals/options</c>
/// lists them). The supplier comes from the route, never from the body.
/// </summary>
/// <param name="MaterialType">A material code, e.g. <c>CRUSHED_CARS_NO_MOTORS</c>.</param>
/// <param name="MaterialTypeOther">The material, in the supplier's words; required for <c>OTHER</c>.</param>
/// <param name="Quantity">More than 0. Optional while the form still sends <paramref name="QuantityText"/> alone.</param>
/// <param name="Unit">NT, GT, MT, LBS or PIECES; optional when <paramref name="QuantityText"/> names it.</param>
/// <param name="QuantityText">What the supplier typed, e.g. "20 NT" or "40,000 lbs". Parsed when there is no <paramref name="Quantity"/>; kept for the audit trail.</param>
/// <param name="Packaging">A packaging code, e.g. <c>CRUSHED_FLATTENED</c>.</param>
/// <param name="ReadyToShipBy">YYYY-MM-DD, today or later (America/Chicago).</param>
/// <param name="AskingPrice">Optional, 0 or more.</param>
/// <param name="AskingPriceUnit">The unit the price is per; same codes as <paramref name="Unit"/>.</param>
/// <param name="AskingPriceText">What the supplier typed, e.g. "$195/NT". Parsed when there is no <paramref name="AskingPrice"/>.</param>
/// <param name="Notes">Up to 4,000 characters.</param>
public sealed record SubmitDealRequest(
    string? MaterialType,
    string? MaterialTypeOther,
    decimal? Quantity,
    string? Unit,
    string? QuantityText,
    string? Packaging,
    string? ReadyToShipBy,
    decimal? AskingPrice,
    string? AskingPriceUnit,
    string? AskingPriceText,
    string? Notes);

/// <param name="DealRecordId">Deal Opportunity Record ID# (3).</param>
/// <param name="DealId">Deal ID (62), a formula, e.g. "1st Class Auto Salvage-Crushed Cars WITHOUT Motors-12-02-2026".</param>
/// <param name="SupplierAccount">Supplier - Account (35).</param>
/// <param name="Status">Status (30).</param>
/// <param name="AgentStatus">Agent Status Formula (59), e.g. "Good Deal"; read after the inventory line.</param>
/// <param name="InventoryLineCreated">Whether the Deal Inventory line was created (false: the deal stands, scoring shows "No Quantity Entered").</param>
public sealed record SubmitDealResponse(
    int DealRecordId,
    string? DealId,
    string? SupplierAccount,
    string? Status,
    string? AgentStatus,
    bool InventoryLineCreated,
    string Message);

public sealed record DealChoiceDto(string Code, string Label, bool Available, bool RequiresOtherText);

/// <summary>The form's dropdowns: codes and labels, in order. <c>available</c> false: not submittable yet (no Quickbase choice).</summary>
public sealed record DealFormOptionsDto(
    IReadOnlyList<DealChoiceDto> MaterialTypes,
    IReadOnlyList<DealChoiceDto> Packagings,
    IReadOnlyList<DealChoiceDto> Units);
