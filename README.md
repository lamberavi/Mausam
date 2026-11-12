# Mausam

ASP.NET Core (C#) weather companion. Live data from [Open-Meteo](https://open-meteo.com/) for forecast, air quality, pollen (where available), UV, soil, and marine conditions.

## Run on Windows

1. Install [.NET 10 SDK](https://dotnet.microsoft.com/download) if it is not already installed.
2. Open a terminal in this folder (`Mausam`).
3. Start the site:

```powershell
dotnet restore
dotnet run --launch-profile http
```

4. Open **http://localhost:5073** in your browser.
5. Search a city, tap **Near me**, or pick a featured city to open the live dashboard.
6. Use **°C / °F** in the header to switch units. Save destinations from the dashboard for travel.
7. Open **Compare** to place two cities side by side.

To stop the server, press `Ctrl+C` in the terminal.

No API key is required. Tide times are lunar estimates for planning only, not navigation. Commute delay is inferred from weather (visibility, rain, fog, storms), not live GPS traffic.

## Audience views on the dashboard

- Health: AQI, pollen, UV, humidity
- Fitness: sunrise/sunset, best running hours, wind, heat
- Beach: waves, water temperature, estimated tides
- Travel: saved destinations, packing, flight-weather flags
- Families: school-run conditions and rain/severe alerts
- Garden: soil moisture, rainfall, frost, planting notes
- Commute: visibility and storm/fog risk
- Events: 14-day forecast, rain chance, comfort index
