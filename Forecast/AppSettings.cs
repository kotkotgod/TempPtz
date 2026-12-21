using System.Text.Json;

namespace WeatherForecast.Forecast;

internal sealed class AppSettings
{
    public string? ProviderName { get; init; }

    public static AppSettings Load()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "appsettings.json");
        if (!File.Exists(path))
            throw new InvalidOperationException("Не найден файл appsettings.json.");

        using var stream = File.OpenRead(path);
        using var document = JsonDocument.Parse(stream);
        if (!document.RootElement.TryGetProperty(nameof(ProviderName), out var nameElement))
            throw new InvalidOperationException("В appsettings.json не задан ProviderName.");

        return new AppSettings
        {
            ProviderName = nameElement.GetString()
        };
    }
}
