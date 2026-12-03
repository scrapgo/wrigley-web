using Microsoft.Extensions.Configuration;
using ScrapGo.Core.Modules.Suppliers.Application.Deals;

namespace ScrapGo.Core.Modules.Suppliers.IntegrationTests.Deals;

/// <summary>The deal options exactly as the API's <c>appsettings.json</c> configures them, so specs test the real maps.</summary>
internal static class DealSpecOptions
{
    public static DealOptions Configured { get; } = Load();

    public static DealQuantityParser Parser { get; } = new(Configured.Units);

    private static DealOptions Load()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "src", "ScrapGo.Core.Api", "appsettings.json")))
        {
            directory = directory.Parent;
        }

        var configuration = new ConfigurationBuilder()
            .AddJsonFile(Path.Combine(directory!.FullName, "src", "ScrapGo.Core.Api", "appsettings.json"))
            .Build();

        var options = new DealOptions();
        configuration.GetSection(DealOptions.SectionName).Bind(options);
        return options;
    }
}
