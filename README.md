<div align="center">

<img src="docs/images/logo.gif" width="440" alt="The ElectronicTools logo: a line of light flows into the letter E, and its arms turn purple, blue and green">

# ElectronicTools

**Small, free tools for your EA games.**<br>
Starting with the one that gives a game its language back.

[![Download](https://img.shields.io/github/v/release/tarasenkofedor/electronictools?include_prereleases&label=download&color=276AFC)](https://github.com/tarasenkofedor/electronictools/releases)
[![Licence: MIT](https://img.shields.io/badge/licence-MIT-35CB90)](LICENSE)
![Windows 10 and 11](https://img.shields.io/badge/Windows-10%20%7C%2011-50368B)
![Unofficial fan project](https://img.shields.io/badge/fan%20project-unofficial-B184EE)

<img src="docs/images/language.png" width="760" alt="The language tool with Dead Space 3 selected">

</div>

> [!IMPORTANT]
> **This is an unofficial fan project.** It is not made, approved, supported by or connected with Electronic Arts in any way, and it
> doesn't pretend to be. EA, the EA app, Dead Space and all other names belong to their owners and are only used to say what the
> tools work with.

## The idea

It began with one evening and one game. Someone bought Dead Space 3, and the EA app would only start it in Russian. There was no
setting for it. The fix turned out to be small, safe and useful for other people, so it became an app with one big button.

Old games are full of small annoyances like that: the wrong language, a tiny resolution, 60 Hz on a 165 Hz screen. Often nobody
fixes them any more. **ElectronicTools is meant to become the box where those little fixes live:** free, open, easy enough for a
kid, and with an undo button for everything.

The language tool is the first one. More will follow, and [you can suggest them](#ideas-are-welcome).

## Download

1. Get **`ElectronicTools.exe`** from the [releases page](https://github.com/tarasenkofedor/electronictools/releases). There is nothing to install.
2. Windows may say **"Windows protected your PC"**, because the program isn't signed. If you got it from this page, click
   **More info → Run anyway**. Please don't turn off your antivirus.
3. It asks for administrator rights, because the settings it changes belong to Windows. If it isn't your PC, ask the owner.

After that, the app can update itself: it tells you when there is a new version.

`SHA256.txt` is optional: it lets you check that your download is the original file. `Get-FileHash ElectronicTools.exe` should show the same code.

## What it can do

| | |
|:---:|:---:|
| <img src="docs/images/pick.png" alt="List of languages with their status"><br>**See which languages are ready** on your PC | <img src="docs/images/question.png" alt="Question before a change"><br>**Switch with one click**, after a clear question |
| <img src="docs/images/guide.png" alt="Animated step by step guide"><br>**Follow along** with animated steps | <img src="docs/images/faq.png" alt="Questions and answers"><br>**Find answers** when something goes wrong |
| <img src="docs/images/welcome.png" alt="Welcome page"><br>**Start easily** with a short intro | <img src="docs/images/news.png" alt="What's new page"><br>**See what's new** in each version |
| <img src="docs/images/languages.png" alt="First page with the list of languages"><br>**Use it in your language**, ten to choose from | <img src="docs/images/about.png" alt="About page with the check for updates"><br>**Stay up to date** with one click |
| <img src="docs/images/settings.png" alt="Settings page"><br>**Set it up your way** | <img src="docs/images/open.png" alt="Welcome slide with a button to GitHub"><br>**Look inside**, the code is open |

- Finds your installed EA games by itself
- Makes a backup first, and **Undo** brings the old language back
- Shows live whether the game and the EA app are closed
- Works with several games at once, each in its own language
- Speaks English, Русский, Українська, Polski, Deutsch, Français, Español, Italiano, Português and Türkçe
- Keeps itself up to date, if you like. It only asks GitHub for the newest version, and you can turn that off
- Doesn't touch saves or game files, and collects nothing

## How to use it

**1. Save and close your game.** If the EA app is downloading something, let it finish.

![Closing the game](guide/step-1.gif)

**2. Exit the EA app.** Open the menu in the top-left corner and choose **Exit**. Closing the window isn't enough.

![Exiting the EA app](guide/step-2.gif)

**3. Check the icons next to the clock.** If the EA icon is still there, right-click it and choose **Exit**.

![Checking next to the clock](guide/step-3.gif)

**4. Open `ElectronicTools.exe`**, pick your game and language, and click **Change language**.

![Changing the language](guide/step-4.gif)

**5. Open the EA app and press Play.**

![Pressing Play](guide/step-5.gif)

| Status | Meaning |
|---|---|
| 🟢 Ready | The files for this language are on your PC. The game may still check that your copy includes it. |
| 🟡 Might work | A newer game. The tool can't tell whether your copy includes this language. Undo it if the game refuses. |
| ⚪ Not on this PC | It can't work until those files are installed. |

## What it can't do

- **It can't download languages.** It only switches to a language whose files are already on your PC.
- **It can't add a language to your copy.** Some copies are sold with one language only, and some games check this when they start:
  "The title is installed in a language that you are not entitled to play". This tool doesn't get around that check, and it never
  will. Click **Undo last change**, and ask EA support or the shop you bought it from.
- If the EA app says **Download** instead of **Play**, exit it and click **Undo last change**.
- Repairing, updating or reinstalling a game can change the language back.

## Tested with

| Game | Change | Version | Result |
|---|---|---|---|
| Dead Space 3 + Awakened (Russian copy, Windows 11) | Russian to English | by hand | ✅ Works, including Awakened |
| Dead Space 3 | English to Russian | 0.9 | ✅ Works |
| Dead Space 3, with Battlefront II installed too | Russian to English | 1.1 | ✅ Works, and Battlefront II stayed in Russian |
| Dead Space 3 | Changed by the author | 2.x | ✅ Works |
| STAR WARS Battlefront II, 2017 (Russian copy) | Russian to English | 1.0 | ❌ The game refused: this copy doesn't include English |

All of this was tried on one Windows 11 PC. Windows 10 isn't tested yet.
**Tried another game?** [Tell us how it went](https://github.com/tarasenkofedor/electronictools/issues/new/choose), so this list can grow.

## What might come next

- **Display fixer:** full resolution and refresh rate for old games
- **FPS unlock** for single-player games that allow it
- **Save backup** before you reinstall
- **Game doctor** that checks for the usual problems

These are ideas, not promises.

## Ideas are welcome

What annoys you in your EA games? Tell us:

- on GitHub: [open an issue](https://github.com/tarasenkofedor/electronictools/issues/new/choose)
- on Telegram: [t.me/business_nonstop](https://t.me/business_nonstop)

Want to build something yourself? Read [CONTRIBUTING.md](CONTRIBUTING.md). You may use and change the code as you like.
Found a wrong word in your language? Every text is in [`src/text`](src/text), and fixing one needs no programming.

<details>
<summary><b>How the language tool works</b></summary>

The EA app starts each game with an environment variable, `EAGameLocale`. Its value comes from the EA app's own install record, not
directly from the registry:

    C:\ProgramData\EA Desktop\530c1147...ad40e\IS

The folder name is SHA3-256("allUsersGenericId"), so it is the same on every PC. The file is encrypted with a key made from the PC's
hardware. When the record has no language for an installed game, the EA app falls back to the `Locale` value in the registry.

So the tool:

1. checks that the game and the EA app are closed, and stops `EABackgroundService`
2. backs up the record and the old registry values to `C:\ProgramData\ElectronicTools`
3. sets `Locale` for the game, but only where the value already exists: in the game's own key, its keys under `Origin Games`, and
   `Origin Games` itself if it carries the name of an add-on of this game
4. deletes the record, which the EA app rebuilds the next time it starts

**Undo** puts the old registry values of the chosen game back and deletes the record again. The saved record isn't copied back,
because it doesn't know about games installed, updated or removed since.

The app remembers its own settings, such as its language, in `HKEY_CURRENT_USER\Software\ElectronicTools`. The record's format was documented
by the [GameFinder wiki](https://github.com/erri120/GameFinder/wiki/EA-Desktop).

</details>

<details>
<summary><b>How updates work</b></summary>

When it opens, and when you click **Check for updates**, the app reads one small text file from the newest release here. It contains the version, size and SHA-256 of
the exe, signed with a key that isn't on GitHub. If you say yes, the app

1. downloads the new exe into memory and checks size, SHA-256 and signature
2. opens it once, invisibly, to see that it works on your PC
3. swaps old and new in a single step, so you always have a working app, even if the power goes out
4. closes and opens again, and Windows asks for permission as always

If anything goes wrong before step 3, nothing is changed. The request tells GitHub your IP address, like any visit to a website, and nothing else about you. **Settings** has a switch for
the automatic search.

</details>

<details>
<summary><b>Build it yourself</b></summary>

You need nothing but Windows; the script uses the compiler that comes with it.

    powershell -ExecutionPolicy Bypass -File build.ps1          builds dist\ElectronicTools.exe
    powershell -ExecutionPolicy Bypass -File build.ps1 -Test    runs the tests on fake games

| File | What's in it |
|---|---|
| `src/Engine.cs` | Finding games, changing languages, undo |
| `src/text` | Every text, one file per language |
| `src/Updater.cs`, `src/Desktop.cs` | Updates, and opening pages without administrator rights |
| `src/Scenes.xaml`, `src/Scenes.cs`, `src/Prism.cs` | The animated pictures and the moving logo |
| `src/Window.xaml`, `src/MainWindow.cs` | The window |

The `guide` folder has every step as a 1920x1080 picture and video, free to use in your own guides.

</details>

## Licence and credits

Code: [MIT](LICENSE). Use it, change it, share it; keep the licence text.
Font: [Onest](https://github.com/googlefonts/onest), SIL Open Font License (`src/fonts/OFL.txt`).
Flags: [flag-icons](https://github.com/lipis/flag-icons), MIT (`src/flags/LICENSE.txt`). The GitHub logo belongs to GitHub and only marks links to it.

ElectronicTools comes without any warranty. You use it at your own risk. All game names, icons and trademarks belong to their owners.
