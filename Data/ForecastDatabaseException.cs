namespace WeatherForecast.Data;

internal sealed class ForecastDatabaseException : Exception
{
    public ForecastDatabaseException(string message)
        : base(message)
    {
    }

    public ForecastDatabaseException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
