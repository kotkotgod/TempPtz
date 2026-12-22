using System.Net.Http.Headers;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging;
using WeatherForecast.Logging;

namespace WeatherForecast.Forecast;

internal sealed class GismeteoForecastProvider : IForecastSource
{
    private const string BaseUrl = "https://www.gismeteo.ru/weather-petrozavodsk-3934/";
    private const string BrowserUserAgent =
        "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0.0.0 Safari/537.36";
    private const int LastAvailableOffset = 9;

    private static readonly HttpClient Http = CreateHttpClient();
    private static readonly TimeZoneInfo MoscowTimeZone = TimeZoneInfo.FindSystemTimeZoneById("Russian Standard Time");
    private readonly ILogger _logger = AppLogging.CreateLogger(nameof(GismeteoForecastProvider));

    private static readonly Regex TimeRowRegex = new(
        @"widget-row-datetime-time""(?<body>.*?)(?=<div class=""widget-row|data-row=)",
        RegexOptions.Singleline | RegexOptions.CultureInvariant);

    private static readonly Regex TimestampRegex = new(
        @"timestamp=""(?<value>\d+)""",
        RegexOptions.CultureInvariant);

    private static readonly Regex AirTemperatureRowRegex = new(
        @"data-row=""temperature-air""(?<body>.*?)(?=data-row=""temperature-heat-index""|<div\s+class=""widget-row)",
        RegexOptions.Singleline | RegexOptions.CultureInvariant);

    private static readonly Regex TemperatureValueRegex = new(
        @"<temperature-value\b[^>]*\bvalue=""(?<value>-?\d+)""",
        RegexOptions.CultureInvariant);

    // Данные прогноза есть только на 10 дней: сегодня и следующие 9 суток.
    // Если запрос приходит на дни позже 10, то для них ничего не запрашиваем, будто данных не нашлось.
    // Почасовые температуры: 03 — ночь, 09 — утро, 15 — день, 21 — вечер.
    // Загружает только выбранные недостающие дни, не дальше 10-го. 
    public async Task<IReadOnlyList<ForecastDay>> FetchAsync(
        IReadOnlyCollection<DateOnly> dates,
        CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var lastAvailable = today.AddDays(LastAvailableOffset);
        var wanted = dates
            .Where(date => date >= today && date <= lastAvailable)
            .Distinct()
            .OrderBy(date => date)
            .ToList();

        if (wanted.Count == 0)
        {
            _logger.LogInformation("Запрошенные даты вне диапазона Gismeteo {Start}–{End}, страницы не загружались.", today, lastAvailable);
            return [];
        }

        var tasks = wanted.Select(date => FetchDayAsync(date, today, cancellationToken)).ToArray();
        var days = await Task.WhenAll(tasks).ConfigureAwait(false);

        _logger.LogInformation("Со страниц Gismeteo взято {Count} из {Requested} запрошенных дн.", days.Length, dates.Count);
        return days;
    }

    // Скачивает страницу одного дня и сразу разбирает её. Отмена пользователя прерывает загрузку.
    private async Task<ForecastDay> FetchDayAsync(DateOnly date, DateOnly today, CancellationToken cancellationToken)
    {
        var url = BuildUrl(date, today);
        string html;
        try
        {
            _logger.LogInformation("Загрузка страницы Gismeteo {Url}.", url);
            html = await Http.GetStringAsync(url, cancellationToken).ConfigureAwait(false);
            _logger.LogInformation("Страница Gismeteo {Url} получена.", url);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (OperationCanceledException ex)
        {
            throw new TimeoutException("Превышено время ожидания ответа Gismeteo.", ex);
        }

        cancellationToken.ThrowIfCancellationRequested();
        var day = ParseDay(html, date);
        _logger.LogInformation("Страница Gismeteo за {Date:dd.MM.yyyy} разобрана.", date);
        return day;
    }

    // Разбирает почасовой ряд страницы и заполняет ночь, утро, день и вечер.
    private ForecastDay ParseDay(string html, DateOnly expectedDate)
    {
        var timeRow = TimeRowRegex.Match(html);
        if (!timeRow.Success)
            throw new ForecastParseException("Не удалось разобрать страницу Gismeteo: нет строки со временем.");

        var stamps = TimestampRegex.Matches(timeRow.Groups["body"].Value);
        if (stamps.Count == 0)
            throw new ForecastParseException("Не удалось разобрать страницу Gismeteo: нет отметок времени.");

        var airRow = AirTemperatureRowRegex.Match(html);
        if (!airRow.Success)
            throw new ForecastParseException("Не удалось разобрать страницу Gismeteo: нет строки температуры воздуха.");

        var values = TemperatureValueRegex.Matches(airRow.Groups["body"].Value);
        if (values.Count == 0)
            throw new ForecastParseException("Не удалось разобрать страницу Gismeteo: нет значений температуры.");

        if (values.Count != stamps.Count)
        {
            throw new ForecastParseException(
                $"Не удалось разобрать страницу Gismeteo: отметок времени {stamps.Count}, значений температуры {values.Count}.");
        }

        var byHour = new Dictionary<int, string>();
        for (var i = 0; i < stamps.Count; i++)
        {
            var utc = DateTimeOffset.FromUnixTimeSeconds(long.Parse(stamps[i].Groups["value"].Value)).UtcDateTime;
            var local = TimeZoneInfo.ConvertTimeFromUtc(utc, MoscowTimeZone);
            var localDate = DateOnly.FromDateTime(local);
            if (localDate != expectedDate)
            {
                throw new ForecastParseException(
                    $"Не удалось разобрать страницу Gismeteo: ожидалась дата {expectedDate:dd.MM.yyyy}, получена {localDate:dd.MM.yyyy}.");
            }

            byHour[local.Hour] = values[i].Groups["value"].Value;
        }

        // 03 — ночь, 09 — утро, 15 — день, 21 — вечер.
        return new ForecastDay
        {
            Date = expectedDate,
            Night = RequireHour(byHour, 3, expectedDate),
            Morning = RequireHour(byHour, 9, expectedDate),
            Day = RequireHour(byHour, 15, expectedDate),
            Evening = RequireHour(byHour, 21, expectedDate)
        };
    }

    private string RequireHour(Dictionary<int, string> byHour, int hour, DateOnly date)
    {
        if (byHour.TryGetValue(hour, out var value) && !string.IsNullOrWhiteSpace(value))
            return value;

        throw new ForecastParseException(
            $"Ошибка разбора: нет температуры за {hour:00}:00 для {date:dd.MM.yyyy}.");
    }

    private static string BuildUrl(DateOnly date, DateOnly today)
    {
        var offset = date.DayNumber - today.DayNumber;
        return offset switch
        {
            0 => BaseUrl,
            1 => BaseUrl + "tomorrow/",
            _ => BaseUrl + (offset + 1) + "-day/"
        };
    }

    private static HttpClient CreateHttpClient()
    {
        var client = new HttpClient
        {
            Timeout = TimeSpan.FromSeconds(30)
        };
        client.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent", BrowserUserAgent);
        client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("text/html"));
        client.DefaultRequestHeaders.AcceptLanguage.ParseAdd("ru-RU,ru;q=0.9");
        return client;
    }
}
