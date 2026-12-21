using System.Data.Common;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using WeatherForecast.Forecast;
using WeatherForecast.Logging;

namespace WeatherForecast.Data;

internal sealed class ForecastRepository
{
    private readonly ILogger _logger = AppLogging.CreateLogger(nameof(ForecastRepository));

    public static async Task EnsureCreatedAsync(CancellationToken cancellationToken)
    {
        try
        {
            await using var db = new ForecastDbContext();
            await db.Database.EnsureCreatedAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex) when (ex is not SqliteException and not DbUpdateException and not DbException)
        {
            throw new ForecastDatabaseException("Не удалось открыть базу данных прогноза.", ex);
        }
    }

    public async Task<Dictionary<DateOnly, ForecastDay>> GetRangeAsync(
        DateOnly start,
        DateOnly end,
        CancellationToken cancellationToken)
    {
        try
        {
            await using var db = new ForecastDbContext();
            var rows = await db.Days
                .Where(x => x.Date >= start && x.Date <= end)
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false);

            _logger.LogInformation("Из базы прочитано {Count} дн. за {Start}–{End}.", rows.Count, start, end);
            return rows.ToDictionary(x => x.Date);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex) when (ex is not ForecastDatabaseException
            and not SqliteException
            and not DbUpdateException
            and not DbException)
        {
            throw new ForecastDatabaseException("Ошибка чтения базы данных прогноза.", ex);
        }
    }

    public async Task SaveAsync(IEnumerable<ForecastDay> days, CancellationToken cancellationToken)
    {
        try
        {
            await using var db = new ForecastDbContext();
            var saved = 0;
            var batchDates = new HashSet<DateOnly>();
            foreach (var day in days)
            {
                cancellationToken.ThrowIfCancellationRequested();

                if (day is null || day.Date == default)
                    throw new ForecastDatabaseException("Нельзя сохранить прогноз без даты.");

                if (!batchDates.Add(day.Date))
                    throw new ForecastDatabaseException($"Нельзя сохранить прогноз: дата {day.Date:dd.MM.yyyy} повторяется.");

                var existing = await db.Days.FindAsync([day.Date], cancellationToken).ConfigureAwait(false);
                if (existing is not null)
                    throw new ForecastDatabaseException($"Нельзя сохранить прогноз: дата {day.Date:dd.MM.yyyy} уже есть в базе.");

                db.Days.Add(day);
                saved++;
            }

            await db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
            _logger.LogInformation("В базу сохранено {Count} новых дн.", saved);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex) when (ex is not ForecastDatabaseException
            and not SqliteException
            and not DbUpdateException
            and not DbException)
        {
            throw new ForecastDatabaseException("Ошибка записи в базу данных прогноза.", ex);
        }
    }
}
