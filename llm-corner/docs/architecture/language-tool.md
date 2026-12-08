# Language Tool

## How the EA app picks a language
It starts each game with the environment variable `EAGameLocale`. The value comes from the app's encrypted install record
`C:\ProgramData\EA Desktop\<StoreFolder>\IS` (`Config.StoreFolder`, the same on every PC), not from the registry. If the record has no
language for an installed game, the EA app falls back to the game's `Locale` registry value and writes a new record.

## What the tool does (`src/Engine.cs`)
- `FindGames`: reads `Locale` values under both registry views, the install folder, and the game's manifest.
- `ReadLocales`: languages and their files. Old manifests list files per language; newer `DiPManifest` games have
  `localeFilters` / `includes`. States: Ready, Missing, Unknown ("Might work").
- `Apply`: checks, stops `EABackgroundService`, backs up, sets `Locale`, deletes the record. An error puts the old values back.
- `Undo` / `LatestChange`: per game, from the backup folder.

## Facts learned the hard way
- A registry edit alone does nothing while the record exists.
- The `Origin Games` root key can carry a `Locale` that belongs to one add-on (Dead Space 3 Awakened). It is only touched if its
  name matches the chosen game.
- Two games at once work: each keeps its own language.
- Some games check the licence at launch. Battlefront II (2017), Russian copy: "not entitled" for English. By design we stop there.
- Repair, update or reinstall can bring the old language back.

Tested games: the table in the root `README.md`.
