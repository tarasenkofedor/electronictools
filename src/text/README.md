# App languages

One file per language, same keys as `en.txt`. Found a mistake? Open an issue or a pull request, also for a single word.

- `key = text`. Keep the key, translate the text. `#` lines are notes; leave them in English.
- `{0}` and `{1}` are filled in by the app: game names, language names ("Deutsch"), times, versions. They can't be declined, so build sentences that
  work with any name, for example "Game language {0}: {1}".
- `\n` is a new line. Keep the number of `\n` in `news.*` lines: each one is a point in the list.
- Friendly and short, like talking to a twelve-year-old. Use the informal "you" if the language has one. No technical words.
- Names stay: ElectronicTools, GitHub, Wi-Fi (WLAN in German), Windows. Endings are fine where the language needs them.
- Texts in quotes inside sentences ("Might work", "Undo last change") must be exactly the app's own words in this language. `Exit`, `Play` and `Download` are the
  words the EA app itself shows in this language.
- Buttons appear in capitals with wide spacing: 22 characters at most, better 16. EA app status lines: 20 at most. Other limits are in the notes.
