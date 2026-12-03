using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ScrapGo.Core.Shared.Kernel.Quickbase;

namespace ScrapGo.Core.Modules.Suppliers.Application.Deals;

public enum DealSubmissionOutcome
{
    /// <summary>Created now (201).</summary>
    Created,

    /// <summary>The same Idempotency-Key was submitted before: its first response (201).</summary>
    Replayed,

    /// <summary>The caller lacks <c>deals.submit</c>.</summary>
    Forbidden,

    /// <summary>No such supplier, or one outside the caller's scope.</summary>
    NotFound,

    /// <summary>Field errors (400).</summary>
    Invalid,

    /// <summary>Another request with this Idempotency-Key is still running (409).</summary>
    InProgress,

    /// <summary>Quickbase refused or failed the deal insert (502).</summary>
    WriteFailed,
}

public sealed record DealSubmissionResult(
    DealSubmissionOutcome Outcome,
    SubmitDealResponse? Deal = null,
    IReadOnlyDictionary<string, string[]>? Errors = null);

/// <summary>
/// Submits a supplier's deal: a Quickbase Deal Opportunity linked to the supplier
/// (field 34), plus the Deal Inventory line Good Deal scoring needs.
/// </summary>
/// <remarks>
/// Order: permission, supplier scope (both before any Quickbase call), validation,
/// the Idempotency-Key claim, the deal insert, the inventory line (its failure doesn't
/// undo the deal), the agent status re-read, then the key's response is stored.
/// </remarks>
public sealed partial class DealSubmissionService(
    IUserContext userContext,
    ISupplierSource suppliers,
    IQuickbaseRecordWriter writer,
    IQuickbaseQueryService queries,
    IIdempotencyStore idempotency,
    IOptions<DealOptions> dealOptions,
    TimeProvider timeProvider,
    ILogger<DealSubmissionService> logger)
{
    public const string SubmittedMessage = "Thanks! Your deal was submitted. We'll get you an offer shortly.";

    public const int MaxIdempotencyKeyLength = 100;

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public async Task<DealSubmissionResult> SubmitAsync(
        int supplierRecordId, SubmitDealRequest request, string? idempotencyKey, CancellationToken cancellationToken)
    {
        if (!await userContext.HasPermissionAsync(SupplierPermissions.SubmitDeal, cancellationToken))
        {
            return new(DealSubmissionOutcome.Forbidden);
        }

        var scope = await userContext.GetSupplierScopeAsync(cancellationToken);
        if (supplierRecordId < 1 || !scope.Includes(supplierRecordId))
        {
            return new(DealSubmissionOutcome.NotFound);
        }

        var options = dealOptions.Value;
        var (deal, errors) = DealRequestValidator.Validate(request, options, new DealQuantityParser(options.Units), Today(options.BusinessTimeZone));
        var key = idempotencyKey?.Trim();
        if (key is not null && !IdempotencyKeyPattern().IsMatch(key))
        {
            errors = new Dictionary<string, string[]>(errors)
            {
                ["Idempotency-Key"] = [$"Use 1 to {MaxIdempotencyKeyLength} letters, digits, '-' or '_' (a UUID works)."],
            };
            deal = null;
        }

        if (deal is null)
        {
            return new(DealSubmissionOutcome.Invalid, Errors: errors);
        }

        var claimScope = $"deal:{supplierRecordId}";
        if (key is not null)
        {
            var claim = await idempotency.BeginAsync(claimScope, key, cancellationToken);
            switch (claim.State)
            {
                case IdempotencyClaimState.Completed:
                    return new(DealSubmissionOutcome.Replayed, JsonSerializer.Deserialize<SubmitDealResponse>(claim.ResponseJson!, Json));
                case IdempotencyClaimState.InProgress:
                    return new(DealSubmissionOutcome.InProgress);
            }
        }

        try
        {
            var result = await CreateAsync(supplierRecordId, deal, key ?? $"srv-{Guid.NewGuid():N}", options, cancellationToken);
            if (key is not null)
            {
                if (result.Outcome == DealSubmissionOutcome.Created)
                {
                    await idempotency.CompleteAsync(claimScope, key, JsonSerializer.Serialize(result.Deal, Json), CancellationToken.None);
                }
                else
                {
                    await idempotency.AbandonAsync(claimScope, key, CancellationToken.None);
                }
            }

            return result;
        }
        catch
        {
            if (key is not null)
            {
                await idempotency.AbandonAsync(claimScope, key, CancellationToken.None);
            }

            throw;
        }
    }

    /// <summary>The form's dropdowns, from configuration.</summary>
    public DealFormOptionsDto GetFormOptions()
    {
        var options = dealOptions.Value;
        return new DealFormOptionsDto(
            [.. options.MaterialTypes.Select(c => new DealChoiceDto(c.Code, c.Label, c.Quickbase is not null, c.RequiresOtherText))],
            [.. options.Packagings.Select(c => new DealChoiceDto(c.Code, c.Label, c.Quickbase is not null, false))],
            [.. options.Units.Select(u => new DealChoiceDto(u.Code, u.Label, true, false))]);
    }

    private async Task<DealSubmissionResult> CreateAsync(
        int supplierRecordId, ValidatedDeal deal, string key, DealOptions options, CancellationToken cancellationToken)
    {
        string? assignTo = null;
        if (options.AutoAssignFromSupplier)
        {
            try
            {
                var supplier = await suppliers.FindByRecordIdAsync(supplierRecordId, cancellationToken);
                if (supplier.Value is null)
                {
                    return new(DealSubmissionOutcome.NotFound);
                }

                assignTo = supplier.Value.LeadAssignedTo?.Id;
            }
            catch (SupplierSourceUnavailableException ex)
            {
                // Assignment is a convenience: submit the deal unassigned rather than fail it.
                logger.LogWarning(ex, "Supplier {RecordId} couldn't be read to assign the deal; submitting it unassigned.", supplierRecordId);
            }
        }

        var submission = new DealSubmission(supplierRecordId, userContext.IdentityPlatformUid ?? "unknown", key, timeProvider.GetUtcNow());

        QuickbaseInsertResult created;
        try
        {
            created = await writer.InsertAsync(
                new QuickbaseInsert(
                    options.DealTableId,
                    [DealRecordBuilder.DealRow(deal, submission, options.DefaultStatus, assignTo)],
                    DealOpportunityFields.FieldsToReturn,
                    // Finds the deal an earlier attempt created, so a 5xx can be retried safely.
                    $"{{{DealOpportunityFields.RelatedSupplier}.EX.'{supplierRecordId}'}}AND{{{DealOpportunityFields.Description}.CT.'{key}'}}"),
                cancellationToken);
        }
        catch (QuickbaseWriteException ex)
        {
            logger.LogError(
                ex, "The deal of supplier {RecordId} (key {IdempotencyKey}) couldn't be created in Quickbase (status {StatusCode}).",
                supplierRecordId, key, ex.StatusCode);
            return new(DealSubmissionOutcome.WriteFailed);
        }

        var dealRecordId = created.CreatedRecordIds[0];
        var fields = created.Records.Count > 0 ? created.Records[0] : new Dictionary<int, JsonNode?>();

        var inventoryCreated = false;
        if (options.CreateInventoryLine)
        {
            try
            {
                await writer.InsertAsync(
                    new QuickbaseInsert(options.InventoryTableId, [DealRecordBuilder.InventoryRow(deal, dealRecordId)], [3]),
                    cancellationToken);
                inventoryCreated = true;
            }
            catch (QuickbaseWriteException ex)
            {
                logger.LogWarning(
                    ex, "Deal {DealRecordId} of supplier {RecordId} was created, but its Deal Inventory line wasn't (status {StatusCode}); scoring will show No Quantity Entered.",
                    dealRecordId, supplierRecordId, ex.StatusCode);
            }
        }

        var agentStatus = Text(fields, DealOpportunityFields.AgentStatusFormula);
        if (inventoryCreated)
        {
            agentStatus = await ReadAgentStatusAsync(options.DealTableId, dealRecordId, cancellationToken) ?? agentStatus;
        }

        logger.LogInformation(
            "Supplier {RecordId} submitted deal {DealRecordId} (inventory line {InventoryLineCreated}).",
            supplierRecordId, dealRecordId, inventoryCreated);

        return new(DealSubmissionOutcome.Created, new SubmitDealResponse(
            dealRecordId,
            Text(fields, DealOpportunityFields.DealId),
            Text(fields, DealOpportunityFields.SupplierAccount),
            Text(fields, DealOpportunityFields.Status) ?? options.DefaultStatus,
            agentStatus,
            inventoryCreated,
            SubmittedMessage));
    }

    /// <summary>Agent Status (59) after the inventory line landed; null when it can't be read (the insert's value stands).</summary>
    private async Task<string?> ReadAgentStatusAsync(string tableId, int dealRecordId, CancellationToken cancellationToken)
    {
        try
        {
            var result = await queries.QueryAsync(
                new QuickbaseQuery(tableId, [DealOpportunityFields.RecordId, DealOpportunityFields.AgentStatusFormula], $"{{3.EX.'{dealRecordId}'}}"),
                forceRefresh: true,
                cancellationToken);

            using var document = JsonDocument.Parse(result.ResponseJson);
            return document.RootElement.TryGetProperty("data", out var data) && data.GetArrayLength() > 0
                && data[0].TryGetProperty("59", out var field) && field.TryGetProperty("value", out var value)
                && value.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(value.GetString())
                    ? value.GetString()
                    : null;
        }
        catch (QuickbaseApiException ex)
        {
            logger.LogWarning(ex, "Agent status of deal {DealRecordId} couldn't be re-read.", dealRecordId);
            return null;
        }
    }

    private static string? Text(IReadOnlyDictionary<int, JsonNode?> fields, int fieldId) =>
        fields.TryGetValue(fieldId, out var node) && node is JsonValue value && value.TryGetValue<string>(out var text) && !string.IsNullOrWhiteSpace(text)
            ? text
            : null;

    private DateOnly Today(string timeZoneId)
    {
        var now = timeProvider.GetUtcNow();
        return DateOnly.FromDateTime(TimeZoneInfo.TryFindSystemTimeZoneById(timeZoneId, out var zone)
            ? TimeZoneInfo.ConvertTime(now, zone).DateTime
            : now.UtcDateTime);
    }

    [GeneratedRegex("^[A-Za-z0-9_-]{1,100}$")]
    private static partial Regex IdempotencyKeyPattern();
}
