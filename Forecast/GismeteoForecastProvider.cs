using System.Globalization;
using System.Net.Http.Headers;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging;
using WeatherForecast.Logging;

namespace WeatherForecast.Forecast;

internal sealed class GismeteoForecastProvider : IForecastSource
{
    private const string ForecastUrl = "https://www.gismeteo.ru/weather-petrozavodsk-3934/3-days/";
    private const string BrowserUserAgent =
        "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0.0.0 Safari/537.36";

    private static readonly HttpClient Http = CreateHttpClient();
    private readonly ILogger _logger = AppLogging.CreateLogger(nameof(GismeteoForecastProvider));

    private static readonly Regex DateRowRegex = new(
        @"widget-row-tod-date"">(?<body>.*?)</div>",
        RegexOptions.Singleline | RegexOptions.CultureInvariant);

    private static readonly Regex DateItemRegex = new(
        @"(?<day>\d{1,2})\s+(?<month>января|февраля|марта|апреля|мая|июня|июля|августа|сентября|октября|ноября|декабря)",
        RegexOptions.CultureInvariant);

    private static readonly Regex AirTemperatureRowRegex = new(
        @"data-row=""temperature-air""(?<body>.*?)(?=data-row=""temperature-heat-index""|<div\s+class=""widget-row)",
        RegexOptions.Singleline | RegexOptions.CultureInvariant);

    private static readonly Regex TemperatureValueRegex = new(
        @"<temperature-value\b[^>]*\bvalue=""(?<value>-?\d+)""",
        RegexOptions.CultureInvariant);

    private static readonly Dictionary<string, int> Months = new()
    {
        ["января"] = 1,
        ["февраля"] = 2,
        ["марта"] = 3,
        ["апреля"] = 4,
        ["мая"] = 5,
        ["июня"] = 6,
        ["июля"] = 7,
        ["августа"] = 8,
        ["сентября"] = 9,
        ["октября"] = 10,
        ["ноября"] = 11,
        ["декабря"] = 12
    };

    public async Task<IReadOnlyList<ForecastDay>> FetchAsync(
        IReadOnlyCollection<DateOnly> dates,
        CancellationToken cancellationToken)
    {
        string html;
        try
        {
            _logger.LogInformation("Загрузка страницы Gismeteo {Url}.", ForecastUrl);
            html = await Http.GetStringAsync(ForecastUrl, cancellationToken).ConfigureAwait(false);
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

        var parsed = Parse(html);
        var wanted = dates as HashSet<DateOnly> ?? [.. dates];
        var days = new List<ForecastDay>();
        foreach (var pair in parsed)
        {
            var date = DateOnly.FromDateTime(pair.Key);
            if (!wanted.Contains(date))
                continue;

            days.Add(new ForecastDay
            {
                Date = date,
                Night = pair.Value.Night,
                Morning = pair.Value.Morning,
                Day = pair.Value.Day,
                Evening = pair.Value.Evening
            });
        }

        _logger.LogInformation("Со страницы Gismeteo взято {Count} из {Requested} запрошенных дн.", days.Count, wanted.Count);
        return days;
    }

    private static Dictionary<DateTime, DayTemperatures> Parse(string html)
    {
        var dateRow = DateRowRegex.Match(html);
        if (!dateRow.Success)
            throw new ForecastParseException("Не удалось разобрать страницу Gismeteo: нет строки с датами.");

        var dates = new List<DateTime>();
        var today = DateTime.Today;
        foreach (Match match in DateItemRegex.Matches(dateRow.Groups["body"].Value))
        {
            var day = int.Parse(match.Groups["day"].Value, CultureInfo.InvariantCulture);
            var monthName = match.Groups["month"].Value;
            var month = Months[monthName];
            dates.Add(ResolveDate(day, month, monthName, today));
        }

        if (dates.Count == 0)
            throw new ForecastParseException("Не удалось разобрать страницу Gismeteo: даты не найдены.");

        var airRow = AirTemperatureRowRegex.Match(html);
        if (!airRow.Success)
            throw new ForecastParseException("Не удалось разобрать страницу Gismeteo: нет строки температуры воздуха.");

        var values = TemperatureValueRegex.Matches(airRow.Groups["body"].Value);
        if (values.Count == 0)
            throw new ForecastParseException("Не удалось разобрать страницу Gismeteo: нет значений температуры.");

        if (values.Count != dates.Count * 4)
        {
            throw new ForecastParseException(
                $"Не удалось разобрать страницу Gismeteo: ожидалось {dates.Count * 4} значений температуры, найдено {values.Count}.");
        }

        var result = new Dictionary<DateTime, DayTemperatures>();
        for (var i = 0; i < dates.Count; i++)
        {
            var offset = i * 4;
            result[dates[i]] = new DayTemperatures(
                values[offset].Groups["value"].Value,
                values[offset + 1].Groups["value"].Value,
                values[offset + 2].Groups["value"].Value,
                values[offset + 3].Groups["value"].Value);
        }

        return result;
    }

    private static DateTime ResolveDate(int day, int month, string monthName, DateTime today)
    {
        DateTime candidate;
        try
        {
            candidate = new DateTime(today.Year, month, day);
        }
        catch (ArgumentOutOfRangeException)
        {
            throw new ForecastParseException(
                $"Не удалось разобрать страницу Gismeteo: некорректная дата {day} {monthName}.");
        }

        if (candidate < today)
            candidate = candidate.AddYears(1);
        return candidate;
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

    private readonly record struct DayTemperatures(string Night, string Morning, string Day, string Evening);
}
