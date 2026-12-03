using System.Globalization;
using System.Text.Json;
using ScrapGo.Core.Modules.QuickbaseEngine.Application.Abstractions;
using ScrapGo.Core.Shared.Kernel.Quickbase;

namespace ScrapGo.Core.Api.Composition;

/// <summary>
/// Read-only operator command for mapping a Quickbase table before writing to it:
/// <c>dotnet run --project src/ScrapGo.Core.Api -- quickbase-fields --table br8c2fswd [--field 24]</c>
/// prints each field's id, label, type, mode, flags and choices;
/// <c>--values 7</c> prints the distinct values of one field instead (e.g. a master choice table).
/// </summary>
/// <remarks>Uses the configured credentials directly (the operator's trust boundary, like
/// <c>bootstrap-site-admin</c>). Never prints the token or any header.</remarks>
internal static class QuickbaseFieldsCommand
{
    public const string Name = "quickbase-fields";

    private const string Usage = $"Usage: {Name} --table <tableId> [--field <fid>] | --table <tableId> --values <fid>";

    public static async Task<int> RunAsync(WebApplication app, string[] args)
    {
        string? table = null;
        int? field = null, values = null;
        for (var i = 0; i + 1 < args.Length; i += 2)
        {
            switch (args[i])
            {
                case "--table": table = args[i + 1]; break;
                case "--field" when int.TryParse(args[i + 1], CultureInfo.InvariantCulture, out var f): field = f; break;
                case "--values" when int.TryParse(args[i + 1], CultureInfo.InvariantCulture, out var v): values = v; break;
                default: await Console.Error.WriteLineAsync(Usage); return 2;
            }
        }

        if (string.IsNullOrWhiteSpace(table) || args.Length % 2 != 0)
        {
            await Console.Error.WriteLineAsync(Usage);
            return 2;
        }

        await using var scope = app.Services.CreateAsyncScope();
        var client = scope.ServiceProvider.GetRequiredService<IQuickbaseClient>();
        try
        {
            if (values is { } valuesField)
            {
                await PrintValuesAsync(client, table, valuesField);
            }
            else
            {
                await PrintFieldsAsync(client, table, field);
            }

            return 0;
        }
        catch (QuickbaseApiException ex)
        {
            await Console.Error.WriteLineAsync(ex.Message);
            return 1;
        }
    }

    private static async Task PrintFieldsAsync(IQuickbaseClient client, string table, int? only)
    {
        using var document = JsonDocument.Parse(await client.GetFieldsAsync(table, CancellationToken.None));
        foreach (var field in document.RootElement.EnumerateArray())
        {
            var id = field.GetProperty("id").GetInt32();
            if (only is { } wanted && id != wanted)
            {
                continue;
            }

            var properties = field.TryGetProperty("properties", out var p) ? p : default;
            Console.WriteLine(string.Join(" | ",
                id.ToString(CultureInfo.InvariantCulture),
                Text(field, "label"),
                Text(field, "fieldType"),
                Text(field, "mode") is { Length: > 0 } mode ? mode : "(stored)",
                Flag(properties, "appendOnly"),
                Flag(properties, "allowNewChoices"),
                Flag(properties, "lookupReferenceFieldId", "lookupRef")));

            if (properties.ValueKind == JsonValueKind.Object
                && properties.TryGetProperty("choices", out var choices) && choices.ValueKind == JsonValueKind.Array)
            {
                foreach (var choice in choices.EnumerateArray())
                {
                    Console.WriteLine($"    choice: {choice}");
                }
            }

            if (properties.ValueKind == JsonValueKind.Object && properties.TryGetProperty("masterChoiceTableId", out var master))
            {
                Console.WriteLine($"    choices from table {master} field {Text(properties, "masterChoiceFieldId")}");
            }
        }
    }

    private static async Task PrintValuesAsync(IQuickbaseClient client, string table, int field)
    {
        using var document = JsonDocument.Parse(await client.QueryRecordsAsync(new QuickbaseQuery(table, [field], Top: 1000), CancellationToken.None));
        var distinct = document.RootElement.GetProperty("data").EnumerateArray()
            .Select(row => row.TryGetProperty(field.ToString(CultureInfo.InvariantCulture), out var cell) ? cell.GetProperty("value").ToString() : "")
            .Where(value => value.Length > 0)
            .Distinct(StringComparer.Ordinal)
            .Order(StringComparer.OrdinalIgnoreCase);

        foreach (var value in distinct)
        {
            Console.WriteLine(value);
        }
    }

    private static string Text(JsonElement element, string name) =>
        element.ValueKind == JsonValueKind.Object && element.TryGetProperty(name, out var value) ? value.ToString() : "";

    private static string Flag(JsonElement properties, string name, string? label = null) =>
        properties.ValueKind == JsonValueKind.Object && properties.TryGetProperty(name, out var value)
        && value.ValueKind is not (JsonValueKind.False or JsonValueKind.Null) && value.ToString() is not ("0" or "")
            ? $"{label ?? name}={value}"
            : "";
}
