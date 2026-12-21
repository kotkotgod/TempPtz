namespace WeatherForecast.Forecast;

internal sealed class ForecastParseException : Exception
{
    public ForecastParseException(string message) : base(message)
    {
    }
}
