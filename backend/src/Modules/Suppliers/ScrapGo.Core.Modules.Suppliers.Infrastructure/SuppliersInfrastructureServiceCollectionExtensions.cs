using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using ScrapGo.Core.Modules.Suppliers.Application.Deals;

namespace ScrapGo.Core.Modules.Suppliers.Infrastructure;

public static class SuppliersInfrastructureServiceCollectionExtensions
{
    /// <summary>The supplier source: the Quickbase Suppliers table via the shared query service.</summary>
    public static IServiceCollection AddSuppliersInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddScoped<ISupplierSource, QuickbaseSupplierSource>();
        services.AddScoped<ISupplierWriter, QuickbaseSupplierWriter>();
        services.AddScoped<IDealSource, QuickbaseDealSource>();

        services
            .AddOptions<ReportTriggerOptions>()
            .Bind(configuration.GetSection(ReportTriggerOptions.SectionName))
            .ValidateDataAnnotations();

        services
            .AddOptions<SupplierDashboardOptions>()
            .Bind(configuration.GetSection(SupplierDashboardOptions.SectionName));

        // Submit a Deal: table ids and the code → Quickbase choice maps (no secrets), checked at startup.
        services
            .AddOptions<DealOptions>()
            .Bind(configuration.GetSection(DealOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        return services;
    }
}