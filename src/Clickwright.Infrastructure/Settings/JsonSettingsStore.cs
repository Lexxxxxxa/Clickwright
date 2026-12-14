using System.Text.Json;
using Clickwright.Core.Settings;

namespace Clickwright.Infrastructure.Settings;

public sealed class JsonSettingsStore(string path) : ISettingsStore
{
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };

    public AppSettings Load()
    {
        try
        {
            var settings = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(path));

            if (settings is { StartStopKey: not null, RecordKey: not null, Click: not null })
            {
                return settings.Normalized();
            }

            return new AppSettings().Normalized();
        }
        catch (Exception exception) when (exception
            is IOException or UnauthorizedAccessException or JsonException or ArgumentException)
        {
            return new AppSettings().Normalized();
        }
    }

    public void Save(AppSettings settings)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, JsonSerializer.Serialize(settings, Options));
    }
}