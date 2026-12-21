using System.Data.Common;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using WeatherForecast.Data;
using WeatherForecast.Forecast;
using WeatherForecast.Logging;

namespace WeatherForecast.Forms;

public partial class TemperatureForm : Form
{
    private readonly IForecastProvider _provider;
    private readonly ILogger _logger = AppLogging.CreateLogger(nameof(TemperatureForm));
    private readonly CancellationTokenSource _formCts = new();
    private CancellationTokenSource? _loadCts;
    private bool _updatingDates;
    private bool _loading;

    internal TemperatureForm(IForecastProvider provider)
    {
        _provider = provider;
        InitializeComponent();
        SetupDatePickers();
        FormClosing += TemperatureForm_FormClosing;
        FormClosed += TemperatureForm_FormClosed;
    }

    private void SetupDatePickers()
    {
        var today = DateTime.Today;
        var horizonEnd = today.AddDays(13);

        _updatingDates = true;
        try
        {
            dtpStart.MinDate = today;
            dtpStart.MaxDate = horizonEnd;
            dtpEnd.MaxDate = horizonEnd;
            dtpEnd.MinDate = today;
            dtpStart.Value = today;
            dtpEnd.Value = today;
        }
        finally
        {
            _updatingDates = false;
        }
    }

    private void DtpStart_ValueChanged(object? sender, EventArgs e)
    {
        if (_updatingDates)
            return;

        _updatingDates = true;
        try
        {
            ClampEndDate();
            dtpEnd.MinDate = dtpStart.Value.Date;
        }
        finally
        {
            _updatingDates = false;
        }
    }

    private void DtpEnd_ValueChanged(object? sender, EventArgs e)
    {
        if (_updatingDates)
            return;

        _updatingDates = true;
        try
        {
            ClampEndDate();
        }
        finally
        {
            _updatingDates = false;
        }
    }

    private void ClampEndDate()
    {
        if (dtpEnd.Value.Date < dtpStart.Value.Date)
            dtpEnd.Value = dtpStart.Value.Date;
    }

    private async void BtnShow_Click(object? sender, EventArgs e)
    {
        if (_loading)
            return;

        _loadCts?.Dispose();
        _loadCts = CancellationTokenSource.CreateLinkedTokenSource(_formCts.Token);
        var token = _loadCts.Token;

        SetLoading(true);
        _logger.LogInformation("Загрузка прогноза {Start:dd.MM.yyyy}–{End:dd.MM.yyyy}.", dtpStart.Value.Date, dtpEnd.Value.Date);

        try
        {
            var rows = await _provider.GetForecastAsync(dtpStart.Value.Date, dtpEnd.Value.Date, token);
            if (IsDisposed || Disposing)
            {
                _logger.LogInformation("Загрузка прогноза отменена.");
                return;
            }

            token.ThrowIfCancellationRequested();

            dgvForecast.Rows.Clear();
            foreach (var row in rows)
            {
                dgvForecast.Rows.Add(
                    row.Date.ToString("dd.MM.yyyy"),
                    DisplayTemp(row.Night),
                    DisplayTemp(row.Morning),
                    DisplayTemp(row.Day),
                    DisplayTemp(row.Evening));
            }

            _logger.LogInformation("Показано {Count} строк прогноза.", rows.Count);
        }
        catch (OperationCanceledException) when (IsDisposed || Disposing || token.IsCancellationRequested)
        {
            _logger.LogInformation("Загрузка прогноза отменена.");
        }
        catch (ObjectDisposedException) when (IsDisposed || Disposing)
        {
            _logger.LogInformation("Загрузка прогноза отменена.");
        }
        catch (TimeoutException ex)
        {
            ShowError("Превышено время ожидания ответа сервера.", ex);
        }
        catch (HttpRequestException ex)
        {
            ShowError("Не удалось загрузить прогноз. Проверьте подключение к сети.", ex);
        }
        catch (ForecastParseException ex)
        {
            ShowError(ex.Message, ex);
        }
        catch (ForecastDatabaseException ex)
        {
            ShowError(ex.Message, ex);
        }
        catch (Exception ex) when (ex is SqliteException or DbUpdateException or DbException)
        {
            ShowError("Ошибка базы данных прогноза.", ex);
        }
        catch (Exception ex)
        {
            ShowError("Не удалось получить прогноз.", ex);
        }
        finally
        {
            if (!IsDisposed)
                SetLoading(false);

            if (IsDisposed || Disposing)
                DisposeCancellationSources();
        }
    }

    private void BtnCancel_Click(object? sender, EventArgs e)
    {
        if (_loadCts is { IsCancellationRequested: false })
        {
            _logger.LogInformation("Пользователь нажал «Отмена».");
            _loadCts.Cancel();
        }
    }

    private void TemperatureForm_FormClosing(object? sender, FormClosingEventArgs e)
    {
        if (_loadCts is { IsCancellationRequested: false })
            _loadCts.Cancel();

        if (!_formCts.IsCancellationRequested)
            _formCts.Cancel();
    }

    private void TemperatureForm_FormClosed(object? sender, FormClosedEventArgs e)
    {
        if (!_loading)
            DisposeCancellationSources();
    }

    private void DisposeCancellationSources()
    {
        _loadCts?.Dispose();
        _loadCts = null;
        _formCts.Dispose();
    }

    private void SetLoading(bool loading)
    {
        if (IsDisposed || Disposing)
            return;

        _loading = loading;
        btnShow.Enabled = !loading;
        btnCancel.Enabled = loading;
        UseWaitCursor = loading;
        Cursor = loading ? Cursors.WaitCursor : Cursors.Default;
    }

    private void ShowError(string message, Exception ex)
    {
        _logger.LogError(ex, "{Message}", message);
        if (!IsDisposed && !Disposing)
            MessageBox.Show(this, message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
    }

    private static string DisplayTemp(string value) =>
        string.IsNullOrWhiteSpace(value) ? "—" : value;
}
