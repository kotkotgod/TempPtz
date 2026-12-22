using Microsoft.Extensions.Logging;
using WeatherForecast.Data;
using WeatherForecast.Logging;

namespace WeatherForecast.Forecast;

internal sealed class CachedForecastProvider : IForecastProvider
{
    private readonly IForecastSource _source;
    private readonly ForecastRepository _store;
    private readonly ILogger _logger = AppLogging.CreateLogger(nameof(CachedForecastProvider));

    public CachedForecastProvider(IForecastSource source, ForecastRepository store)
    {
        _source = source;
        _store = store;
    }

    // Сначала читает базу, затем запрашивает только недостающие даты.
    // Сохраняет дни лишь после полной успешной загрузки.
    // Для дат без данных возвращает пустые строки.
    public async Task<IReadOnlyList<ForecastDay>> GetForecastAsync(
        DateTime start,
        DateTime end,
        CancellationToken cancellationToken)
    {
        var startDate = DateOnly.FromDateTime(start.Date);
        var endDate = DateOnly.FromDateTime(end.Date);

        var stored = await _store.GetRangeAsync(startDate, endDate, cancellationToken).ConfigureAwait(false);
        var missing = new List<DateOnly>();
        for (var date = startDate; date <= endDate; date = date.AddDays(1))
        {
            if (!stored.ContainsKey(date))
                missing.Add(date);
        }

        if (missing.Count > 0)
        {
            _logger.LogInformation("В базе нет {Count} дн., загружаем источник.", missing.Count);
            var fetched = await _source.FetchAsync(missing, cancellationToken).ConfigureAwait(false);
            var toSave = new List<ForecastDay>();
            foreach (var day in fetched)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (!missing.Contains(day.Date) || stored.ContainsKey(day.Date))
                    continue;

                if (string.IsNullOrWhiteSpace(day.Night) ||
                    string.IsNullOrWhiteSpace(day.Morning) ||
                    string.IsNullOrWhiteSpace(day.Day) ||
                    string.IsNullOrWhiteSpace(day.Evening))
                {
                    continue;
                }

                toSave.Add(day);
                stored[day.Date] = day;
            }

            if (toSave.Count > 0)
                await _store.SaveAsync(toSave, cancellationToken).ConfigureAwait(false);
        }
        else
        {
            _logger.LogInformation("Все даты диапазона {Start}–{End} найдены в базе.", startDate, endDate);
        }

        var rows = new List<ForecastDay>();
        for (var date = startDate; date <= endDate; date = date.AddDays(1))
        {
            if (stored.TryGetValue(date, out var day))
            {
                rows.Add(day);
            }
            else
            {
                rows.Add(new ForecastDay { Date = date });
            }
        }

        return rows;
    }
}
