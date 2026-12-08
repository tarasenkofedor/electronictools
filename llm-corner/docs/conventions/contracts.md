# Critical Contracts

Code that breaks one of these is a defect even if it "works". Never renumber.

- **C1.** Docs ship with the code: one change = one commit, with its entry in `history/changelog/`.
- **C2.** Nothing is written before all checks pass: the game and the EA app are closed, the language exists, the backup is
  complete and matches (`src/Engine.cs`, `Apply`). An error after that rolls back.
- **C3.** Every change can be undone, per game. Undo never depends on another game's change (`Undo`, `LatestChange`).
- **C4.** Undo doesn't copy the EA app's old install record back: it would not know games installed since. The record is deleted
  and the EA app rebuilds it.
- **C5.** Only settings that already exist are changed, only for the chosen game: `Locale` values in the registry today, a game's own
  settings file for later tools. Every new tool follows C2, C3 and C7 too.
- **C6.** The app goes online only to look for and download its own updates from this GitHub repo. It sends nothing about the user, and they can
  turn the automatic search off. It never starts a game or the EA app.
- **C7.** The backup folder is only open to administrators, a linked or foreign-owned folder is refused, and other accounts lose any
  access they got (`PrepareBackups`). The app never deletes in a ProgramData folder it didn't just make itself.
- **C8.** One portable exe with no installer. It runs on Windows 10 and 11 with the .NET Framework that is already there.
- **C9.** The newest version in `CHANGELOG.md` equals the program's version (a test checks this). The app shows that file as "What's new".
- **C10.** Every animation is a function of time and can be frozen at any moment (`Scene.Seek`); the guide videos depend on it.
  If Windows is set to show fewer animations, scenes show their still picture.
- **C11.** Frozen from 2.6 on, because old copies depend on it: the repo address, `v<version>` tags, the names `ElectronicTools.exe` and `update.txt`, every
  byte of the `update.txt` format, `--check`, and the bridge when keys change (`../operations/releases.md`). The address and the keys can't be changed from outside the exe.
- **C12.** A version number is published once. `latest` never points at a release without a valid `update.txt`.

Changing a contract needs a decision in `../../decisions/` and the updates here, in the same commit.
