# Прогноз погоды в Петрозаводске

Приложение Windows Forms показывает прогноз температуры в Петрозаводске: дата, ночь, утро, день и вечер. Диапазон дат — с сегодняшнего дня и не дальше чем на 14 дней. Данные берутся с Gismeteo, сохраняются в локальную базу и при повторном запросе читаются из неё.

## Сборка

Нужен .NET SDK 10.

```text
dotnet build WeatherForecast.csproj
```

Запуск из исходников:

```text
dotnet run --project WeatherForecast.csproj
```

Готовые сборки лежат в Releases: обычная framework-dependent сборка и self-contained сборка. В каждом архиве есть `appsettings.json`.
