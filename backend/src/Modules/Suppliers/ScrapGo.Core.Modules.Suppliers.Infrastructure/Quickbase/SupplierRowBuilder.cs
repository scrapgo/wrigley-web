using System.Globalization;
using System.Text.Json.Nodes;

namespace ScrapGo.Core.Modules.Suppliers.Infrastructure.Quickbase;

/// <summary>
/// Builds Suppliers table (<c>bqrcgnatz</c>) rows from validated, normalized requests. Pure.
/// </summary>
/// <remarks>
/// <para>
/// Clearing (<paramref name="clear"/> true, an update): a null value is written as the
/// field's empty value: <c>""</c> for text, dropdowns, dates and users; JSON null for
/// numbers and record links; false for checkboxes. On a create, nulls aren't written, so
/// Quickbase applies its defaults.
/// </para>
/// <para>Dates are <c>yyyy-MM-dd</c>; date/times are UTC ISO 8601; users are <c>{"id": …}</c>.</para>
/// <para>Every row is checked against <see cref="SuppliersTable.Writable"/>.</para>
/// </remarks>
public static class SupplierRowBuilder
{
    /// <summary>A create's row: only the values given.</summary>
    public static IReadOnlyDictionary<int, JsonNode?> CreateRow(SaveSupplierRequest request) =>
        Guard(Build(request, clear: false));

    /// <summary>An update's row: Record ID#, the top-level fields, and every field of each group sent.</summary>
    public static IReadOnlyDictionary<int, JsonNode?> UpdateRow(int recordId, SaveSupplierRequest request)
    {
        var row = Build(request, clear: true);
        Guard(row);
        row[SuppliersTable.RecordId] = recordId;
        return row;
    }

    /// <summary>A Target Pricing — Progress Rail update's row: Record ID# and the five writable fields.</summary>
    public static IReadOnlyDictionary<int, JsonNode?> TargetPricingProgressRailRow(
        int recordId, SupplierTargetPricingProgressRailInput request)
    {
        var row = new Row(clear: true);
        TargetPricingProgressRail(row, request);
        Guard(row.Fields);
        row.Fields[SuppliersTable.RecordId] = recordId;
        return row.Fields;
    }

    private static Dictionary<int, JsonNode?> Build(SaveSupplierRequest request, bool clear)
    {
        var row = new Row(clear);
        row.Text(SuppliersTable.Account, request.Account);
        row.Text(SuppliersTable.StreetAddress, request.StreetAddress);
        row.Text(SuppliersTable.City, request.City);
        row.Text(SuppliersTable.State, request.State);
        row.Text(SuppliersTable.Country, request.Country);
        row.Text(SuppliersTable.ZipCode, request.ZipCode);
        row.Text(SuppliersTable.PaymentTerms, request.PaymentTerms is { } terms ? QuickbasePaymentTerms.ToQuickbase(terms) : null);
        row.User(SuppliersTable.LeadAssignedTo, request.LeadAssignedTo);
        row.Check(SuppliersTable.DeadFreight, request.DeadFreight is { } deadFreight ? QuickbaseDeadFreight.ToQuickbase(deadFreight) : null);

        if (request.Profile is { } p)
        {
            row.Text(SuppliersTable.CompanyType, p.CompanyType);
            row.Text(SuppliersTable.AlternativeName, p.AlternativeName);
            row.Text(SuppliersTable.Phone, p.Phone);
            row.Text(SuppliersTable.CompanyPhone, p.CompanyPhone);
            row.Text(SuppliersTable.AlternatePhone, p.AlternatePhone);
            row.Text(SuppliersTable.LocalPhone, p.LocalPhone);
            row.Text(SuppliersTable.Website, p.Website);
            row.Text(SuppliersTable.Street2, p.Street2);
            row.Text(SuppliersTable.ProvinceOfCanada, p.ProvinceOfCanada);
            row.Text(SuppliersTable.SalesRegion, p.SalesRegion);
            row.Number(SuppliersTable.Latitude, p.Latitude);
            row.Number(SuppliersTable.Longitude, p.Longitude);
            row.Text(SuppliersTable.DotNumber, p.DotNumber);
            row.Text(SuppliersTable.FederalTaxId, p.FederalTaxId);
            row.Check(SuppliersTable.Headquarters, p.Headquarters);
            row.Number(SuppliersTable.RelatedSupplierParent, p.RelatedSupplierParent);
            row.Check(SuppliersTable.CurrentCustomer, p.CurrentCustomer);
            row.Text(SuppliersTable.HouseAccount, p.HouseAccount);
            row.Check(SuppliersTable.GoodSupplier, p.GoodSupplier);
            row.Check(SuppliersTable.AccountNameMisspelled, p.AccountNameMisspelled);
            row.Check(SuppliersTable.OutOfBusiness, p.OutOfBusiness);
            row.Check(SuppliersTable.RemoveFromAllReports, p.RemovedFromAllReports);
            row.Number(SuppliersTable.RelatedSupplierOffice,
                p.RelatedSupplierOffice is { } office ? int.Parse(office, NumberStyles.None, CultureInfo.InvariantCulture) : null);
            row.Check(SuppliersTable.RentsMobileCrusher, p.RentsMobileCrusher);
            row.Check(SuppliersTable.NeedsMobileCrusher, p.NeedsMobileCrusher);
            row.Check(SuppliersTable.ShredderProvidesMobileCrushing, p.ShredderProvidesMobileCrushing);
            row.Text(SuppliersTable.BubbleId, p.BubbleId);
            row.Number(SuppliersTable.CietradeId, p.CietradeId);
            row.Number(SuppliersTable.OldRecordId, p.OldRecordId);
            row.Text(SuppliersTable.Keyword, p.Keyword);
            row.Text(SuppliersTable.LkqCompanyNo, p.LkqCompanyNo);
            row.Text(SuppliersTable.LkqPlantManagerEmail, p.LkqPlantManagerEmail);
        }

        if (request.Address is { } a)
        {
            row.Text(SuppliersTable.AddressStreet1, a.Street1);
            row.Text(SuppliersTable.AddressStreet2, a.Street2);
            row.Text(SuppliersTable.AddressCity, a.City);
            row.Text(SuppliersTable.AddressRegion, a.Region);
            row.Text(SuppliersTable.AddressPostalCode, a.PostalCode);
            row.Text(SuppliersTable.AddressCountry, a.Country);
        }

        if (request.Lead is { } l)
        {
            row.Text(SuppliersTable.LeadSource, l.LeadSource);
            row.Text(SuppliersTable.Stage, l.Stage);
            row.User(SuppliersTable.LeadOwner, l.LeadOwner);
            row.Timestamp(SuppliersTable.DateAssigned, l.DateAssigned);
            row.Text(SuppliersTable.LatestLeadStatus, l.LatestLeadStatus);
            row.Check(SuppliersTable.OkToAssign, l.OkToAssign);
            row.Text(SuppliersTable.Action, l.Action);
            row.Text(SuppliersTable.InfoQuality, l.InfoQuality);
            row.Text(SuppliersTable.CallStatus, l.CallStatus);
            row.Date(SuppliersTable.CallDate, l.CallDate);
            row.Date(SuppliersTable.FollowUpDate, l.FollowUpDate);
            row.Date(SuppliersTable.DayOfWeekToBeCalled, l.DayOfWeekToBeCalled);
            row.Check(SuppliersTable.CallBackTomorrow, l.CallBackTomorrow);
            row.Text(SuppliersTable.LastCallStage, l.LastCallStage);
            row.Number(SuppliersTable.RelatedSupplierStatus, l.RelatedSupplierStatus);
        }

        if (request.RelatedContact is { } contact)
        {
            row.Number(SuppliersTable.RelatedContact, contact.RecordId);
        }

        if (request.Settlement is { } s)
        {
            row.Text(SuppliersTable.Terms, s.Terms);
            row.Date(SuppliersTable.SettlementStartDate, s.StartDate);
            row.Date(SuppliersTable.SettlementEndDate, s.EndDate);
            row.Date(SuppliersTable.SettlementPaymentDate, s.PaymentDate);
            row.Number(SuppliersTable.MinimumWeightLbs, s.MinimumWeightLbs);
        }

        if (request.TargetPricing is { } pricing)
        {
            row.Number(SuppliersTable.RelatedTargetPrice, pricing.RelatedTargetPrice);
        }

        if (request.CallProspectStatus is { } status)
        {
            row.Text(SuppliersTable.LastCallResult,
                status.LastCallResult is { } result ? QuickbaseDropdowns.ToQuickbase(LastCallResults.Catalog, result) : null);
            row.Text(SuppliersTable.SupplierObjections,
                status.SupplierObjection is { } objection ? QuickbaseDropdowns.ToQuickbase(SupplierObjections.Catalog, objection) : null);
            row.Timestamp(SuppliersTable.CallBackDate, status.CallBackDate);
        }

        if (request.YardCapabilities is { } y)
        {
            row.Check(SuppliersTable.CrusherOnSite, y.CrusherOnSite);
            row.Check(SuppliersTable.LoggerOnSite, y.LoggerOnSite);
            row.Check(SuppliersTable.LoadFlatbeds, y.LoadFlatbeds);
            row.Check(SuppliersTable.LoadDumps, y.LoadDumps);
            row.Check(SuppliersTable.MobileCrusher, y.MobileCrusher);
            row.Check(SuppliersTable.CanExport, y.CanExport);
            row.Check(SuppliersTable.HasGaylordBoxes, y.HasGaylordBoxes);
            row.Check(SuppliersTable.BalerOnSite, y.BalerOnSite);
            row.Check(SuppliersTable.HasScale, y.HasScale);
            row.Check(SuppliersTable.LoadVanTrailers, y.LoadVanTrailers);
            row.Check(SuppliersTable.HasLoadWrap, y.HasLoadWrap);
            row.Check(SuppliersTable.UsesOwnTrucks, y.UsesOwnTrucks);
            row.Check(SuppliersTable.RailAccess, y.RailAccess);
        }

        if (request.TargetPricingProgressRail is { } rail)
        {
            TargetPricingProgressRail(row, rail);
        }

        return row.Fields;
    }

    private static void TargetPricingProgressRail(Row row, SupplierTargetPricingProgressRailInput rail)
    {
        row.Number(SuppliersTable.TargetOffer, rail.TargetOffer);
        row.Text(SuppliersTable.TargetUom, rail.TargetUom);
        row.Number(SuppliersTable.TrucksPerWeek, rail.TrucksPerWeek);
        row.Number(SuppliersTable.TargetFreightPerUom, rail.TargetFreightPerUom);
        row.Number(SuppliersTable.TargetFreightCost, rail.TargetFreightCost);
    }

    /// <summary>Refuses a row with a field outside <see cref="SuppliersTable.Writable"/> (a formula, lookup or built-in).</summary>
    private static Dictionary<int, JsonNode?> Guard(Dictionary<int, JsonNode?> row) =>
        row.Keys.FirstOrDefault(fieldId => !SuppliersTable.Writable.Contains(fieldId)) is var bad and not 0
            ? throw new InvalidOperationException($"Field {bad} isn't writable on Suppliers.")
            : row;

    private sealed class Row(bool clear)
    {
        public Dictionary<int, JsonNode?> Fields { get; } = [];

        public void Text(int fieldId, string? value) => Set(fieldId, value is null ? null : JsonValue.Create(value), "");

        public void Number(int fieldId, decimal? value) => Set(fieldId, value is { } v ? JsonValue.Create(v) : null, null);

        public void Number(int fieldId, int? value) => Set(fieldId, value is { } v ? JsonValue.Create(v) : null, null);

        public void Check(int fieldId, bool? value) => Set(fieldId, value is { } v ? JsonValue.Create(v) : null, false);

        public void Date(int fieldId, DateOnly? value) =>
            Set(fieldId, value is { } v ? JsonValue.Create(v.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)) : null, "");

        public void Timestamp(int fieldId, DateTimeOffset? value) =>
            Set(fieldId, value is { } v ? JsonValue.Create(v.UtcDateTime.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture)) : null, "");

        public void User(int fieldId, SupplierUserDto? value) =>
            Set(fieldId, value is { Id: { } id } ? new JsonObject { ["id"] = id } : null, "");

        /// <param name="empty">The field's empty value, written for null on an update (a JSON null when null).</param>
        private void Set(int fieldId, JsonNode? value, JsonNode? empty)
        {
            if (value is not null)
            {
                Fields[fieldId] = value;
            }
            else if (clear)
            {
                Fields[fieldId] = empty;
            }
        }
    }
}
