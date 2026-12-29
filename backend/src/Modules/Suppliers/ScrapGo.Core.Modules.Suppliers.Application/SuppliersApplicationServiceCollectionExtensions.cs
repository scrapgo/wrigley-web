using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http;
using ScrapGo.Core.Modules.Suppliers.Application.Deals;

namespace ScrapGo.Core.Modules.Suppliers.Application;

public static class SuppliersApplicationServiceCollectionExtensions
{
    /// <summary>The Suppliers module's application services: <see cref="SupplierService"/>, <see cref="DealService"/>, and the report trigger.</summary>
    public static IServiceCollection AddSuppliersApplication(this IServiceCollection services)
    {
        services
            .AddScoped<SupplierService>()
            .AddScoped<SupplierWriteService>()
            .AddScoped<DealService>()
            .AddScoped<ReportTriggerService>()
            .AddScoped<DealSubmissionService>();

        // DealOptions is bound by the Infrastructure extension; its maps are checked here.
        services.AddSingleton<Microsoft.Extensions.Options.IValidateOptions<DealOptions>, DealOptionsValidator>();

        // The webhook client has no resilience pipeline: it is a one-shot
        // outbound call, so a plain HttpClient from the factory is enough.
        services.AddHttpClient(ReportTriggerService.HttpClientFactoryName);

        return services;
    }
}