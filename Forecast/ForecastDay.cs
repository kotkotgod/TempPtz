namespace WeatherForecast.Forecast;

internal sealed class ForecastDay
{
    public DateOnly Date { get; set; }
    public string Night { get; set; } = "";
    public string Morning { get; set; } = "";
    public string Day { get; set; } = "";
    public string Evening { get; set; } = "";
}
