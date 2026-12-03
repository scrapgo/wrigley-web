using System.ComponentModel.DataAnnotations;

namespace ScrapGo.Core.Modules.Suppliers.Application.Deals;

/// <summary>
/// Submit a Deal settings, bound from <c>SupplierPortal:Deals</c>. The value maps
/// (portal code → exact Quickbase choice) live here, in configuration, so a label or
/// choice change is a config change, not a code change. No secrets.
/// </summary>
public sealed class DealOptions
{
    public const string SectionName = "SupplierPortal:Deals";

    /// <summary>Quickbase Deal Opportunity table.</summary>
    [Required]
    public string DealTableId { get; set; } = "br8c2fswd";

    /// <summary>Quickbase Deal Inventory ("In stock items") table, child of the deal by field 11.</summary>
    [Required]
    public string InventoryTableId { get; set; } = "bscpxjrw3";

    /// <summary>Status (fid 30) of a new deal; must be one of the field's choices.</summary>
    [Required]
    public string DefaultStatus { get; set; } = "Deal Uploaded";

    /// <summary>Also create the Deal Inventory line that Good Deal scoring (fid 59) reads.</summary>
    public bool CreateInventoryLine { get; set; } = true;

    /// <summary>Read the supplier first and copy its Lead Assigned To into Assigned To (fid 7), with Date Assigned (fid 13).</summary>
    public bool AutoAssignFromSupplier { get; set; }

    /// <summary>"Today" for <c>readyToShipBy</c>.</summary>
    [Required]
    public string BusinessTimeZone { get; set; } = "America/Chicago";

    /// <summary>Material Type (fid 22) choices, in the form's order.</summary>
    public List<DealChoice> MaterialTypes { get; set; } = [];

    /// <summary>Packaging → Preparation (fid 24) choices, in the form's order.</summary>
    public List<DealChoice> Packagings { get; set; } = [];

    /// <summary>Units → Measurement (fid 23) and Deal Inventory Unit of Measure (fid 8).</summary>
    public List<DealUnit> Units { get; set; } = [];
}

/// <param name="Code">The stable code the portal sends, e.g. <c>CRUSHED_CARS_NO_MOTORS</c>.</param>
/// <param name="Label">What the form shows.</param>
/// <param name="Quickbase">The exact Quickbase choice; null when there is none yet (submitting it is refused).</param>
/// <param name="RequiresOtherText">The code is "Other": the supplier's own text is required.</param>
public sealed class DealChoice
{
    public string Code { get; set; } = string.Empty;

    public string Label { get; set; } = string.Empty;

    public string? Quickbase { get; set; }

    public bool RequiresOtherText { get; set; }
}

public sealed class DealUnit
{
    /// <summary>NT, GT, MT, LBS or PIECES.</summary>
    public string Code { get; set; } = string.Empty;

    public string Label { get; set; } = string.Empty;

    public string Quickbase { get; set; } = string.Empty;

    /// <summary>Words the quantity and price parser accepts for this unit, e.g. "ton", "tons", "net tons".</summary>
    public List<string> Aliases { get; set; } = [];
}

/// <summary>Checks the maps at startup: codes present, unique and complete.</summary>
public sealed class DealOptionsValidator : Microsoft.Extensions.Options.IValidateOptions<DealOptions>
{
    public Microsoft.Extensions.Options.ValidateOptionsResult Validate(string? name, DealOptions options)
    {
        var errors = new List<string>();

        void Check(string list, IEnumerable<(string Code, string Label, string? Quickbase)> items, bool quickbaseRequired)
        {
            var all = items.ToList();
            if (all.Count == 0)
            {
                errors.Add($"{SectionName(list)} is empty.");
            }

            foreach (var (code, label, quickbase) in all)
            {
                if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(label))
                {
                    errors.Add($"{SectionName(list)} has an entry without a code or label.");
                }

                if (quickbaseRequired && string.IsNullOrWhiteSpace(quickbase))
                {
                    errors.Add($"{SectionName(list)}:{code} has no Quickbase value.");
                }
            }

            foreach (var duplicate in all.GroupBy(item => item.Code, StringComparer.OrdinalIgnoreCase).Where(group => group.Count() > 1))
            {
                errors.Add($"{SectionName(list)} lists {duplicate.Key} more than once.");
            }
        }

        Check(nameof(options.MaterialTypes), options.MaterialTypes.Select(c => (c.Code, c.Label, c.Quickbase)), quickbaseRequired: false);
        Check(nameof(options.Packagings), options.Packagings.Select(c => (c.Code, c.Label, c.Quickbase)), quickbaseRequired: false);
        Check(nameof(options.Units), options.Units.Select(u => (u.Code, u.Label, (string?)u.Quickbase)), quickbaseRequired: true);

        foreach (var alias in options.Units.SelectMany(u => u.Aliases.Select(a => (Unit: u.Code, Alias: a.Trim())))
                     .GroupBy(a => a.Alias, StringComparer.OrdinalIgnoreCase).Where(g => g.Select(a => a.Unit).Distinct().Count() > 1))
        {
            errors.Add($"Unit alias '{alias.Key}' belongs to more than one unit.");
        }

        return errors.Count == 0
            ? Microsoft.Extensions.Options.ValidateOptionsResult.Success
            : Microsoft.Extensions.Options.ValidateOptionsResult.Fail(errors);
    }

    private static string SectionName(string list) => $"{DealOptions.SectionName}:{list}";
}
