# Ideas for the Next Tools

Not promises. Each one needs a look at real games first, an undo, and its own FAQ section in the app (operator's rule).

| Idea | Notes |
|---|---|
| **Display fixer** (next in line) | Old games start in a low resolution or at 60 Hz. Dead Space 3: `%LOCALAPPDATA%\EA Games\Dead Space 3\system.txt` has `Window.WideScreen`, `Window.Width`, `Window.Height`, `Window.Hz`, VSync and `FOVScale`. Proven by hand: 2560x1440 works. Not proven: whether the game honours `Hz`. |
| **FPS unlock** | Only where the game's own settings allow it, per game, with a warning where physics depend on the frame rate. Never in online games with anti-cheat. |
| **Save backup** | Copy and restore save folders, especially before reinstalling. |
| **Game doctor** | One page that checks the usual trouble: missing runtimes, wrong drive, old overlays, leftover launchers. Reads only. |
| **Skip intro videos** | Only with the game's own launch options or settings. |
| **Community game list** | Which games switch well, filled from GitHub issues. Shipped inside the app, so it goes online only for updates (C6). |

People suggest ideas on GitHub (issue template "Idea") and Telegram.
