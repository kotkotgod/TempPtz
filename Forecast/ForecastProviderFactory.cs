using WeatherForecast.Data;

namespace WeatherForecast.Forecast;

internal static class ForecastProviderFactory
{
    public static IForecastProvider Create(ForecastRepository store, AppSettings settings)
    {
        var providerName = settings.ProviderName;
        IForecastSource source;
        if (string.Equals(providerName, "Gismeteo", StringComparison.OrdinalIgnoreCase))
            source = new GismeteoForecastProvider();
        else
            throw new InvalidOperationException($"Неизвестный ProviderName: {providerName}.");

        return new CachedForecastProvider(source, store);
    }
}
