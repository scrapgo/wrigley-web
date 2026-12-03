using ScrapGo.Core.Modules.Suppliers.Application.Suppliers;

namespace ScrapGo.Core.Modules.Suppliers.Application.Deals;

/// <summary>
/// Where deal opportunities live: the Quickbase Deal Opportunity table
/// (Infrastructure's <c>QuickbaseDealSource</c>). Performs no authorization;
/// <see cref="DealService"/> checks the caller first.
/// </summary>
public interface IDealSource
{
    /// <summary>
    /// A page of deal opportunities, optionally filtered.
    /// </summary>
    /// <param name="statuses">Only deals with one of these statuses; empty for every status.</param>
    /// <param name="supplierRecordId">Only deals for this supplier; null for all suppliers.</param>
    /// <param name="dateFrom">Only deals created on or after this date; null for no lower bound.</param>
    /// <param name="dateTo">Only deals created on or before this date; null for no upper bound.</param>
    /// <param name="search">Free-text search across Deal ID, Supplier, Material, Summary, Status.</param>
    /// <param name="since">Only deals created after this timestamp; null for no lower bound.</param>
    /// <param name="skip">Number of records to skip.</param>
    /// <param name="top">Maximum records to return (1-1000).</param>
    /// <param name="sortBy">Field to sort by (RecordId, DateCreated, Status, etc.).</param>
    /// <param name="sortDir">Sort direction.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <param name="forceRefresh">Bypass the cache read when newly written data must be visible.</param>
    /// <exception cref="DealSourceUnavailableException">The source failed and nothing cached could be served.</exception>
    Task<Sourced<DealPage>> ListAsync(
        IReadOnlyList<string>? statuses,
        int? supplierRecordId,
        DateOnly? dateFrom,
        DateOnly? dateTo,
        string? search,
        DateTime? since,
        int skip,
        int top,
        string? sortBy,
        string? sortDir,
        CancellationToken cancellationToken,
        bool forceRefresh = false);
}

/// <summary>A value plus how fresh it is (Quickbase data is served through a cache).</summary>
public sealed record Sourced<T>(T Value, DataFreshness Freshness);

/// <summary>A page of deal opportunities.</summary>
public sealed record DealPage(IReadOnlyList<DealListItemDto> Items, int TotalRecords);

/// <summary>One deal opportunity in a list view.</summary>
public sealed record DealListItemDto(
    int RecordId,
    string? DealId,
    int? RelatedSupplier,
    string? SupplierAccount,
    string? MaterialType,
    decimal? Quantity,
    string? Measurement,
    string? Preparation,
    string? Availability,
    decimal? TargetPrice,
    string? Summary,
    string? Status,
    string? AgentStatus,
    DateTimeOffset? DateCreated);

/// <summary>The deal source failed (e.g. Quickbase down) and no cached copy could stand in.</summary>
public sealed class DealSourceUnavailableException(string message, Exception? innerException = null)
    : Exception(message, innerException);
