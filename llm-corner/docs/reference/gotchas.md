# Gotchas

Symptom first. Add one when a cause was not obvious.

- **The exe crashes at start, but all tests pass.** The test harness creates the window differently. Work that needs the window
  belongs in `Win.Loaded`. Always open the built exe.
- **Exported videos have frames in the wrong order.** Starting a storyboard for every seek races with the clock. `Scene.Seek` begins and
  pauses once, then only seeks. A test covers it.
- **`csc` says the exe is in use.** Someone has the app open. Don't close it for them; move the old exe away or wait.
- **Undo brought back the wrong state.** Restoring the saved install record forgets games installed since (contract C4).
- **A script says the EA app is closed, but it is running.** `Select-Object` followed by `exit 0` can lose its output in PowerShell. Print
  explicit strings.
- **Headless browsers can lock the Windows account.** Chromium tests for an empty Windows password in every new browser profile. Each start
  of headless Edge or Chrome with a fresh `--user-data-dir` counts as a failed sign-in, and ten in ten minutes lock the user out.
  Use `design-lab/sheet.ps1`: one fixed profile, one browser at a time, and it stops by itself if the counter rises.
- **A hairline shows between two shapes that touch.** Antialiasing. Let one lie a little over the other, or draw one outline.
- **An exe won't let itself be replaced.** Windows keeps the name of a running exe busy until the file has a second name. Make a hard link first, then move the new file over it.
- **A browser opened by the app runs as administrator.** Everything an elevated app starts is elevated too. Use `Desktop.Open`, which
  asks the Windows desktop to open it. 2.6 borrowed the desktop's token instead (`CreateProcessWithTokenW`), and that failed on a real PC; tests without admin rights
  couldn't see it.
- **Capitals look wrong in Turkish or German.** Use `Words.Culture`; "GitHub" and "ß" need care (`MainWindow.Label`).
- **The app doesn't start on an older Windows 10.** XAML is loaded at runtime, so a property newer than .NET 4.6.2 (like `AutomationProperties.LiveSetting`) only fails there.
- **The admin question can't be automated.** Tests and screenshots use `__COMPAT_LAYER=RunAsInvoker`, where changing a language isn't possible.
