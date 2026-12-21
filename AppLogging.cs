using Microsoft.Extensions.Logging;

namespace WeatherForecast;

internal static class AppLogging
{
    public static ILoggerFactory Factory { get; } = LoggerFactory.Create(builder =>
    {
        builder.SetMinimumLevel(LogLevel.Information);
        builder.AddDebug();
        builder.AddProvider(new FileLoggerProvider(Path.Combine(AppContext.BaseDirectory, "forecast.log")));
    });

    public static ILogger CreateLogger(string categoryName) => Factory.CreateLogger(categoryName);
}

internal sealed class FileLoggerProvider : ILoggerProvider
{
    private readonly string _path;
    private readonly object _gate = new();

    public FileLoggerProvider(string path)
    {
        _path = path;
    }

    public ILogger CreateLogger(string categoryName) => new FileLogger(categoryName, _path, _gate);

    public void Dispose()
    {
    }
}

internal sealed class FileLogger : ILogger
{
    private readonly string _categoryName;
    private readonly string _path;
    private readonly object _gate;

    public FileLogger(string categoryName, string path, object gate)
    {
        _categoryName = categoryName;
        _path = path;
        _gate = gate;
    }

    public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

    public bool IsEnabled(LogLevel logLevel) => logLevel >= LogLevel.Information;

    public void Log<TState>(
        LogLevel logLevel,
        EventId eventId,
        TState state,
        Exception? exception,
        Func<TState, Exception?, string> formatter)
    {
        if (!IsEnabled(logLevel))
            return;

        var line = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} [{logLevel}] {_categoryName}: {formatter(state, exception)}";
        if (exception is not null)
            line += Environment.NewLine + exception;

        lock (_gate)
        {
            File.AppendAllText(_path, line + Environment.NewLine);
        }
    }
}
