# The App: Window, Scenes, Build, Tests

- **Window:** `Window.xaml` is loaded with `XamlReader`; `MainWindow.cs` finds elements by name. Pages: Welcome, Language (tabs Switch,
  How to use it, FAQ), What's new, Settings, About. The first start asks for the app's language. Question, progress, success and error share one pop-up card.
- **A new tool** = a new side menu entry, its page with the same three tabs, its texts and FAQ in `src/text`, its engine in its own file.
- **Old pop-up:** F2 in the question pop-up switches between the new and the old design (`SwitchQuestionDesign`). Remove the loser
  once the operator picks.
- **Scenes:** `Scenes.xaml` draws on a 640 x 360 canvas, `Scenes.cs` moves it with one storyboard per scene. `Seek` freezes any moment.
- **Logo animation:** `Prism.cs` draws every frame from `Time`. A test compares its last frame with the real logo.
- **Build:** `build.ps1` compiles with the in-box `csc`. Fonts and flags go into `<assembly>.g.resources`, which WPF needs to find them.
- **Texts:** `src/text/<code>.txt`, read by `Words.cs` (DEC-007). What isn't a resource in XAML is filled in by `MainWindow.Translate`, also after a language change.
- **Buttons** are connected with `On(button, pause, action)`, which ignores clicks that come too fast. A new pop-up ignores answers for 0.3 s (`CardPause`).
- **Updates:** `Updater.cs` looks, downloads, tries out and replaces; `MainWindow` shows it; `Desktop.cs` opens pages and the new version without admin rights (DEC-006).
- **Settings:** `Engine[name]`, in `HKCU\Software\ElectronicTools`.
- **Tests:** `tests/Tests.cs` (engine), `tests/UpdateTests.cs` (updater against a fake GitHub), `tests/real-update.ps1` (a real update between two test builds), `tests/WindowTests.cs` (the real window), `tests/Art.cs` (icon, guide pictures, videos).
  `-Shots <folder>` saves a picture of every screen.
