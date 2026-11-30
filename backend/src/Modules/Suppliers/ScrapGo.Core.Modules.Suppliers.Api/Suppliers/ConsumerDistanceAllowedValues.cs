namespace ScrapGo.Core.Modules.Suppliers.Api.Suppliers;

/// <summary>The Consumer Distances <c>sortBy</c> values for Swagger (the columns).</summary>
public sealed class ConsumerDistanceSortFieldValues : IOpenApiAllowedValues
{
    public IReadOnlyList<string> Values => ConsumerDistanceFilter.SortFields;
}

/// <summary>The Consumer Distances <c>sortDir</c> values for Swagger.</summary>
public sealed class ConsumerDistanceSortDirectionValues : IOpenApiAllowedValues
{
    public IReadOnlyList<string> Values => ConsumerDistanceFilter.SortDirections;
}

/// <summary>The Consumer Distances <c>radiusBasis</c> values for Swagger.</summary>
public sealed class RadiusBasisValues : IOpenApiAllowedValues
{
    public IReadOnlyList<string> Values => ConsumerDistanceFilter.RadiusBases;
}
