# Privacy policy

G19 Studio by Weathered Orchid stores preferences, the selected city, image paths and lighting values in %LOCALAPPDATA%\G19Studio\settings.json. It reads hardware metrics and Windows media session information, including artwork, for local display. Studio has no analytics, advertising, crash reporting or automatic update check. It does not send your media, photos or hardware readings to Weathered Orchid.

## Optional weather

Weather is off on a fresh install. Setting a city sends its name to geocoding-api.open-meteo.com and the returned coordinates to api.open-meteo.com over HTTPS. Open-Meteo receives your IP address and request data. See [Open-Meteo terms and privacy](https://open-meteo.com/en/terms). Requests repeat about every 20 minutes while Studio runs, even in the tray. The explicit --weather-test diagnostic requests London. Data is provided by [Open-Meteo](https://open-meteo.com/) under [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/).

To stop weather updates, clear the city and click Set city. Setup also offers to disable a previously saved city. To erase preferences, exit Studio from the tray and delete settings.json. Removing Studio does not automatically remove this file.

Setup uses the local Windows driver store. It does not download a driver. Windows may perform its own device or security checks. GitHub handles downloads under its [privacy statement](https://docs.github.com/en/site-policy/privacy-policies/github-general-privacy-statement).
