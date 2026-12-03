using Microsoft.Extensions.DependencyInjection;
using ScrapGo.Core.Modules.QuickbaseEngine.Application.Queries;
using ScrapGo.Core.Modules.QuickbaseEngine.Application.Writes;

namespace ScrapGo.Core.Modules.QuickbaseEngine.Application;

public static class QuickbaseEngineApplicationServiceCollectionExtensions
{
    public static IServiceCollection AddQuickbaseEngineApplication(this IServiceCollection services)
    {
        // Scoped: it depends on the per-request DbContext through the cache store.
        services.AddScoped<IQuickbaseQueryService, QuickbaseQueryService>();

        // Scoped: it runs its duplicate check through the (scoped) query service.
        services.AddScoped<IQuickbaseRecordWriter, QuickbaseRecordWriter>();

        return services;
    }
}
