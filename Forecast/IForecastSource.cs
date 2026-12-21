namespace WeatherForecast.Forecast;

internal interface IForecastSource
{
    Task<IReadOnlyList<ForecastDay>> FetchAsync(
        IReadOnlyCollection<DateOnly> dates,
        CancellationToken cancellationToken);
}
