namespace WeatherForecast;

internal sealed class ForecastParseException : Exception
{
    public ForecastParseException(string message) : base(message)
    {
    }
}
