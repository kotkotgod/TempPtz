namespace WeatherForecast.Forecast;

internal interface IForecastProvider
{
    Task<IReadOnlyList<ForecastDay>> GetForecastAsync(
        DateTime start,
        DateTime end,
        CancellationToken cancellationToken);
}
