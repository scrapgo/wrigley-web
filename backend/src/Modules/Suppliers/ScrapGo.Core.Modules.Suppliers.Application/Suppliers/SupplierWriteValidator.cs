using System.Globalization;
using System.Net.Mail;

namespace ScrapGo.Core.Modules.Suppliers.Application.Suppliers;

/// <summary>
/// Checks and normalizes supplier writes before anything reaches Quickbase: text is
/// trimmed (blank becomes null), closed dropdowns become their exact Quickbase text,
/// and bad values become field errors keyed by their camelCase JSON path
/// (e.g. <c>profile.houseAccount</c>). Pure.
/// </summary>
/// <remarks>
/// Closed dropdowns are the Quickbase fields that refuse new choices: a value outside
/// them would come back as a Quickbase line error (a 502), so it's a 400 here instead.
/// Open dropdowns (Stage, Sales Region, Province, Action, Info Quality) take any text.
/// </remarks>
public static class SupplierWriteValidator
{
    public const int MaxTextLength = 4000;

    /// <summary>Field 11's choices. Oregon is the one state spelled out (its field help says so).</summary>
    public static readonly IReadOnlyList<string> States =
    [
        "AK", "AL", "AZ", "AR", "CA", "CZ", "CO", "CT", "DE", "DC", "FL", "GA", "GU", "HI", "ID", "IL", "IN", "IA", "KS", "KY",
        "LA", "ME", "MD", "MA", "MI", "MN", "MS", "MO", "MT", "NE", "NV", "NH", "NJ", "NM", "NY", "NC", "ND", "OH", "OK", "Oregon",
        "PA", "PR", "RI", "SC", "SD", "TN", "TX", "UT", "VT", "VI", "VA", "WA", "WV", "WI", "WY",
    ];

    /// <summary>Field 298's choices (the address field spells Oregon "OR").</summary>
    public static readonly IReadOnlyList<string> Regions = [.. States.Select(state => state == "Oregon" ? "OR" : state)];

    public static readonly IReadOnlyList<string> Countries = ["United States", "Canada"];

    public static readonly IReadOnlyList<string> HouseAccounts = ["Yes", "No"];

    public static readonly IReadOnlyList<string> LatestLeadStatuses = ["Warm", "Cold", "Hot"];

    public static readonly IReadOnlyList<string> CallStatuses = ["Hot", "Warm", "Cold", "Not a good deal", "Bad Info"];

    public static readonly IReadOnlyList<string> Terms = ["Net 5", "Net 10"];

    public static readonly IReadOnlyList<string> TargetUoms = ["NT", "lbs", "GT", "CWT"];

    public static (SaveSupplierRequest? Request, IReadOnlyDictionary<string, string[]> Errors) Validate(SaveSupplierRequest? request)
    {
        var errors = new Errors();
        if (request is null)
        {
            errors.Add("", "A request body is required.");
            return (null, errors.Map);
        }

        var account = Text(request.Account, "account", errors);
        if (account is null)
        {
            errors.Add("account", "Account (the supplier's name) is required.");
        }

        var state = string.Equals(request.State?.Trim(), "OR", StringComparison.OrdinalIgnoreCase)
            ? "Oregon"
            : Choice(request.State, States, "state", errors);

        var normalized = request with
        {
            Account = account,
            StreetAddress = Text(request.StreetAddress, "streetAddress", errors),
            City = Text(request.City, "city", errors),
            State = state,
            Country = Choice(request.Country, Countries, "country", errors),
            ZipCode = Text(request.ZipCode, "zipCode", errors),
            LeadAssignedTo = User(request.LeadAssignedTo, "leadAssignedTo", errors),
            Profile = request.Profile is { } profile ? Profile(profile, errors) : null,
            Address = request.Address is { } address ? Address(address, errors) : null,
            Lead = request.Lead is { } lead ? Lead(lead, errors) : null,
            RelatedContact = request.RelatedContact is { } contact
                ? contact with { RecordId = RecordId(contact.RecordId, "relatedContact.recordId", errors) }
                : null,
            Settlement = request.Settlement is { } settlement ? Settlement(settlement, errors) : null,
            TargetPricing = request.TargetPricing is { } pricing
                ? pricing with { RelatedTargetPrice = RecordId(pricing.RelatedTargetPrice, "targetPricing.relatedTargetPrice", errors) }
                : null,
            TargetPricingProgressRail = request.TargetPricingProgressRail is { } rail
                ? TargetPricingProgressRail(rail, "targetPricingProgressRail.", errors)
                : null,
        };

        return errors.Map.Count == 0 ? (normalized, errors.Map) : (null, errors.Map);
    }

    /// <summary>The body of <c>PUT …/target-pricing-progress-rail</c>; error keys have no prefix.</summary>
    public static (SupplierTargetPricingProgressRailInput? Request, IReadOnlyDictionary<string, string[]> Errors) Validate(
        SupplierTargetPricingProgressRailInput? request)
    {
        var errors = new Errors();
        if (request is null)
        {
            errors.Add("", "A request body is required.");
            return (null, errors.Map);
        }

        var normalized = TargetPricingProgressRail(request, "", errors);
        return errors.Map.Count == 0 ? (normalized, errors.Map) : (null, errors.Map);
    }

    private static SupplierProfileInput Profile(SupplierProfileInput profile, Errors errors)
    {
        const string p = "profile.";
        if (profile.Latitude is < -90 or > 90)
        {
            errors.Add(p + "latitude", "Use a latitude from -90 to 90.");
        }

        if (profile.Longitude is < -180 or > 180)
        {
            errors.Add(p + "longitude", "Use a longitude from -180 to 180.");
        }

        var office = Text(profile.RelatedSupplierOffice, p + "relatedSupplierOffice", errors);
        if (office is not null && !int.TryParse(office, NumberStyles.None, CultureInfo.InvariantCulture, out _))
        {
            errors.Add(p + "relatedSupplierOffice", "Use a whole number (a supplier's Record ID#).");
        }

        var email = Text(profile.LkqPlantManagerEmail, p + "lkqPlantManagerEmail", errors);
        if (email is not null && !MailAddress.TryCreate(email, out _))
        {
            errors.Add(p + "lkqPlantManagerEmail", "Use an email address.");
        }

        return profile with
        {
            CompanyType = Text(profile.CompanyType, p + "companyType", errors),
            AlternativeName = Text(profile.AlternativeName, p + "alternativeName", errors),
            Phone = Text(profile.Phone, p + "phone", errors),
            CompanyPhone = Text(profile.CompanyPhone, p + "companyPhone", errors),
            AlternatePhone = Text(profile.AlternatePhone, p + "alternatePhone", errors),
            LocalPhone = Text(profile.LocalPhone, p + "localPhone", errors),
            Website = Text(profile.Website, p + "website", errors),
            Street2 = Text(profile.Street2, p + "street2", errors),
            ProvinceOfCanada = Text(profile.ProvinceOfCanada, p + "provinceOfCanada", errors),
            SalesRegion = Text(profile.SalesRegion, p + "salesRegion", errors),
            DotNumber = Text(profile.DotNumber, p + "dotNumber", errors),
            FederalTaxId = Text(profile.FederalTaxId, p + "federalTaxId", errors),
            RelatedSupplierParent = RecordId(profile.RelatedSupplierParent, p + "relatedSupplierParent", errors),
            HouseAccount = Choice(profile.HouseAccount, HouseAccounts, p + "houseAccount", errors),
            RelatedSupplierOffice = office,
            BubbleId = Text(profile.BubbleId, p + "bubbleId", errors),
            Keyword = Text(profile.Keyword, p + "keyword", errors),
            LkqCompanyNo = Text(profile.LkqCompanyNo, p + "lkqCompanyNo", errors),
            LkqPlantManagerEmail = email,
        };
    }

    private static SupplierAddressInput Address(SupplierAddressInput address, Errors errors) => address with
    {
        Street1 = Text(address.Street1, "address.street1", errors),
        Street2 = Text(address.Street2, "address.street2", errors),
        City = Text(address.City, "address.city", errors),
        Region = Choice(address.Region, Regions, "address.region", errors),
        PostalCode = Text(address.PostalCode, "address.postalCode", errors),
        Country = Text(address.Country, "address.country", errors),
    };

    private static SupplierLeadInput Lead(SupplierLeadInput lead, Errors errors)
    {
        const string p = "lead.";
        return lead with
        {
            LeadSource = Text(lead.LeadSource, p + "leadSource", errors),
            Stage = Text(lead.Stage, p + "stage", errors),
            LeadOwner = User(lead.LeadOwner, p + "leadOwner", errors),
            LatestLeadStatus = Choice(lead.LatestLeadStatus, LatestLeadStatuses, p + "latestLeadStatus", errors),
            Action = Text(lead.Action, p + "action", errors),
            InfoQuality = Text(lead.InfoQuality, p + "infoQuality", errors),
            CallStatus = Choice(lead.CallStatus, CallStatuses, p + "callStatus", errors),
            LastCallStage = Text(lead.LastCallStage, p + "lastCallStage", errors),
            RelatedSupplierStatus = RecordId(lead.RelatedSupplierStatus, p + "relatedSupplierStatus", errors),
        };
    }

    private static SupplierSettlementInput Settlement(SupplierSettlementInput settlement, Errors errors)
    {
        if (settlement is { StartDate: { } start, EndDate: { } end } && start > end)
        {
            errors.Add("settlement.endDate", "The end date must be on or after the start date.");
        }

        if (settlement.MinimumWeightLbs is < 0)
        {
            errors.Add("settlement.minimumWeightLbs", "Use 0 or more.");
        }

        return settlement with { Terms = Choice(settlement.Terms, Terms, "settlement.terms", errors) };
    }

    private static SupplierTargetPricingProgressRailInput TargetPricingProgressRail(
        SupplierTargetPricingProgressRailInput rail, string prefix, Errors errors)
    {
        NotNegative(rail.TargetOffer, prefix + "targetOffer", errors);
        NotNegative(rail.TrucksPerWeek, prefix + "trucksPerWeek", errors);
        NotNegative(rail.TargetFreightCost, prefix + "targetFreightCost", errors);
        if (rail.TargetFreightPerUom is <= 0)
        {
            errors.Add(prefix + "targetFreightPerUom", "Use more than 0 (Target Cost of Freight divides by it).");
        }

        return rail with { TargetUom = Choice(rail.TargetUom, TargetUoms, prefix + "targetUom", errors) };
    }

    private static void NotNegative(decimal? value, string key, Errors errors)
    {
        if (value is < 0)
        {
            errors.Add(key, "Use 0 or more.");
        }
    }

    private static string? Text(string? value, string key, Errors errors)
    {
        var text = string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        if (text is { Length: > MaxTextLength })
        {
            errors.Add(key, $"Use at most {MaxTextLength} characters.");
        }

        return text;
    }

    /// <summary>A closed dropdown's exact Quickbase text, matched without regard to case.</summary>
    private static string? Choice(string? value, IReadOnlyList<string> choices, string key, Errors errors)
    {
        var text = Text(value, key, errors);
        if (text is null)
        {
            return null;
        }

        var match = choices.FirstOrDefault(choice => choice.Equals(text, StringComparison.OrdinalIgnoreCase));
        if (match is null)
        {
            errors.Add(key, $"Use one of: {string.Join(", ", choices)}.");
        }

        return match;
    }

    private static int? RecordId(int? value, string key, Errors errors)
    {
        if (value is < 1)
        {
            errors.Add(key, "Use a Record ID# (1 or more), or null.");
        }

        return value;
    }

    /// <summary>Users are written by id (the value read back in <c>id</c>); a user object without one is an error.</summary>
    private static SupplierUserDto? User(SupplierUserDto? user, string key, Errors errors)
    {
        if (user is null)
        {
            return null;
        }

        if (string.IsNullOrWhiteSpace(user.Id))
        {
            errors.Add(key + ".id", "Give the Quickbase user's id (as read), or send null to clear.");
            return user;
        }

        return user with { Id = user.Id.Trim() };
    }

    private sealed class Errors
    {
        private readonly Dictionary<string, List<string>> _errors = new(StringComparer.Ordinal);

        public IReadOnlyDictionary<string, string[]> Map => _errors.ToDictionary(e => e.Key, e => e.Value.ToArray());

        public void Add(string key, string message)
        {
            if (!_errors.TryGetValue(key, out var messages))
            {
                _errors[key] = messages = [];
            }

            messages.Add(message);
        }
    }
}
