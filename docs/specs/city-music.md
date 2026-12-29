# Music per city

Songs are in `Assets/_Game/Resources/Audio/Music/`. Which one plays is decided in `Core/City/CitySounds.cs` (`MusicPeriod`, `Tracks`).

| City | Hours | Song |
|---|---|---|
| Home | 6 to 11 | `morning_families` |
| Home | 11 to 17 | `day_opinions` and `day_autumn`, taking turns |
| Home | 17 to 21 | `evening_city_in_the_rearview` |
| Home | 21 to 6 | `night_dream_pop` |
| Each other city | 6 to 17 | `<city>_day` and `<city>_day_2`, taking turns |
| Each other city | 17 to 6 | `<city>_evening` |

City ids: `portsol`, `kirabashi`, `alpenhof`, `bellacosta`, `rivermouth`. No song is shared between cities.

- A new song starts when the city or the period changes, or when the song ends. It cross-fades in 3 s, after any fade already running.
- Watching the food truck plays home's music, as it plays home's sounds.
- To swap a song, replace the file and keep its name.
- The checks only see that the files exist. Whether a song fits its city, Kenneth judges by ear.
