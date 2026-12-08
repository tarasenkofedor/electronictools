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
- **The admin question can't be automated.** Tests and screenshots use `__COMPAT_LAYER=RunAsInvoker`, where changing a language isn't possible.
