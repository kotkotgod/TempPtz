using WeatherForecast.Data;
using WeatherForecast.Forecast;
using WeatherForecast.Forms;

namespace WeatherForecast;

static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();

        IForecastProvider provider;
        try
        {
            var settings = AppSettings.Load();
            var store = new ForecastRepository();
            ForecastRepository.EnsureCreatedAsync(CancellationToken.None).GetAwaiter().GetResult();
            provider = ForecastProviderFactory.Create(store, settings);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Ошибка запуска", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        Application.Run(new TemperatureForm(provider));
    }
}
