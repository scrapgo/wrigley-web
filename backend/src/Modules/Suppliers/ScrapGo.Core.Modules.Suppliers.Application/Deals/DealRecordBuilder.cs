using System.Globalization;
using System.Text;
using System.Text.Json.Nodes;

namespace ScrapGo.Core.Modules.Suppliers.Application.Deals;

/// <summary>
/// The Quickbase Deal Opportunity table's field ids (<c>br8c2fswd</c>), in one place.
/// Checked against the live schema with <c>quickbase-fields --table br8c2fswd</c>.
/// </summary>
public static class DealOpportunityFields
{
    public const int RecordId = 3;
    public const int AssignedTo = 7;
    public const int Availability = 9;
    public const int DateAssigned = 13;

    /// <summary>Text, append-only.</summary>
    public const int Description = 16;
    public const int Summary = 17;

    /// <summary>Multi-select: always sent as an array.</summary>
    public const int MaterialType = 22;
    public const int Measurement = 23;

    /// <summary>Multi-select (choices from table bqrcjbwma field 7): always sent as an array.</summary>
    public const int Preparation = 24;
    public const int Quantity = 25;
    public const int Status = 30;
    public const int TargetPrice = 31;

    /// <summary>The supplier link (numeric, → Suppliers field 3). Lookups (35, 36, 51, …) fill from it.</summary>
    public const int RelatedSupplier = 34;
    public const int SupplierAccount = 35;
    public const int DealStatusFormula = 56;
    public const int AgentStatusFormula = 59;
    public const int DealId = 62;

    /// <summary>Every field this API may write. Anything else (lookups such as 51, formulas, 1–5) is refused before sending.</summary>
    public static readonly IReadOnlySet<int> Writable = new HashSet<int>
    {
        RelatedSupplier, MaterialType, Quantity, Measurement, Preparation, Availability, TargetPrice, Summary, Description,
        Status, AssignedTo, DateAssigned,
    };

    public static readonly IReadOnlyList<int> FieldsToReturn = [RecordId, DealId, SupplierAccount, AgentStatusFormula, DealStatusFormula, Status];
}

/// <summary>The Deal Inventory table's field ids (<c>bscpxjrw3</c>). Field 9 (lbs) is a formula: never written.</summary>
public static class DealInventoryFields
{
    public const int Quantity = 7;
    public const int UnitOfMeasure = 8;
    public const int RelatedDeal = 11;

    public static readonly IReadOnlySet<int> Writable = new HashSet<int> { RelatedDeal, Quantity, UnitOfMeasure };
}

/// <summary>Who and when, for the description's audit block.</summary>
public sealed record DealSubmission(int SupplierRecordId, string PortalUser, string IdempotencyKey, DateTimeOffset SubmittedAt);

/// <summary>Builds the Quickbase rows for a validated deal. Pure.</summary>
public static class DealRecordBuilder
{
    public const string PortalMarker = "--- Submitted via Supplier Portal ---";

    /// <param name="assignTo">The supplier's Lead Assigned To user id, when auto-assigning.</param>
    public static IReadOnlyDictionary<int, JsonNode?> DealRow(
        ValidatedDeal deal, DealSubmission submission, string status, string? assignTo = null)
    {
        var row = new Dictionary<int, JsonNode?>
        {
            [DealOpportunityFields.RelatedSupplier] = submission.SupplierRecordId,
            [DealOpportunityFields.MaterialType] = new JsonArray(deal.Material.Quickbase!),
            [DealOpportunityFields.Quantity] = deal.Quantity,
            [DealOpportunityFields.Measurement] = deal.Unit.Quickbase,
            [DealOpportunityFields.Preparation] = new JsonArray(deal.Packaging.Quickbase!),
            [DealOpportunityFields.Availability] = $"Ready to ship by {Us(deal.ReadyToShipBy)}",
            [DealOpportunityFields.Summary] = Summary(deal),
            [DealOpportunityFields.Description] = Description(deal, submission),
            [DealOpportunityFields.Status] = status,
        };

        if (deal.AskingPrice is { } price)
        {
            row[DealOpportunityFields.TargetPrice] = price;
        }

        if (assignTo is not null)
        {
            row[DealOpportunityFields.AssignedTo] = new JsonObject { ["id"] = assignTo };
            row[DealOpportunityFields.DateAssigned] = submission.SubmittedAt.UtcDateTime.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture);
        }

        return Guard(row, DealOpportunityFields.Writable, "Deal Opportunity");
    }

    public static IReadOnlyDictionary<int, JsonNode?> InventoryRow(ValidatedDeal deal, int dealRecordId) =>
        Guard(
            new Dictionary<int, JsonNode?>
            {
                [DealInventoryFields.RelatedDeal] = dealRecordId,
                [DealInventoryFields.Quantity] = deal.Quantity,
                [DealInventoryFields.UnitOfMeasure] = deal.Unit.Quickbase,
            },
            DealInventoryFields.Writable,
            "Deal Inventory");

    /// <summary><c>Portal: Crushed Cars w/o Motors · 20 NT · Crushed / Flattened · ready 12/15/2026 · ask $195.00/NT</c></summary>
    public static string Summary(ValidatedDeal deal)
    {
        var material = deal.MaterialOther is { } other ? $"{deal.Material.Label}: {other}" : deal.Material.Label;
        var summary = $"Portal: {material} · {Number(deal.Quantity)} {deal.Unit.Label} · {deal.Packaging.Label} · ready {Us(deal.ReadyToShipBy)}";
        return deal.AskingPrice is { } price ? $"{summary} · ask {Price(price, deal.AskingPriceUnit)}" : summary;
    }

    /// <summary>The supplier's material (for Other) and notes, then the portal's audit block.</summary>
    public static string Description(ValidatedDeal deal, DealSubmission submission)
    {
        var text = new StringBuilder();
        if (deal.MaterialOther is { } other)
        {
            text.Append("Material (Other): ").Append(other).Append("\n\n");
        }

        if (deal.Notes is { } notes)
        {
            text.Append(notes).Append("\n\n");
        }

        text.Append(PortalMarker).Append('\n')
            .Append("Quantity entered: ").Append(deal.QuantityText ?? $"{Number(deal.Quantity)} {deal.Unit.Label}").Append('\n')
            .Append("Asking price entered: ").Append(deal.AskingPriceText ?? (deal.AskingPrice is { } p ? Price(p, deal.AskingPriceUnit) : "none")).Append('\n')
            .Append("Asking price unit: ").Append(deal.AskingPriceUnit?.Label ?? "not given").Append('\n')
            .Append("Submitted at: ").Append(submission.SubmittedAt.UtcDateTime.ToString("yyyy-MM-dd HH:mm:ss 'UTC'", CultureInfo.InvariantCulture)).Append('\n')
            .Append("Submitted by: ").Append(submission.PortalUser).Append('\n')
            .Append("Idempotency key: ").Append(submission.IdempotencyKey);

        return text.ToString();
    }

    /// <summary>Refuses a row with a field outside the allow-list (a lookup like 51, a formula, a built-in).</summary>
    private static IReadOnlyDictionary<int, JsonNode?> Guard(Dictionary<int, JsonNode?> row, IReadOnlySet<int> writable, string table) =>
        row.Keys.FirstOrDefault(fieldId => !writable.Contains(fieldId)) is var bad and not 0
            ? throw new InvalidOperationException($"Field {bad} isn't writable on {table}.")
            : row;

    private static string Us(DateOnly date) => date.ToString("MM/dd/yyyy", CultureInfo.InvariantCulture);

    private static string Number(decimal value) => value.ToString("#,0.##", CultureInfo.InvariantCulture);

    private static string Price(decimal price, DealUnit? unit) =>
        $"${price.ToString("#,0.00##", CultureInfo.InvariantCulture)}{(unit is null ? "" : $"/{unit.Label}")}";
}
