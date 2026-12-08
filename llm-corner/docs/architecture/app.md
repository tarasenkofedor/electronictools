# The App: Window, Scenes, Build, Tests

- **Window:** `Window.xaml` is loaded with `XamlReader`; `MainWindow.cs` finds elements by name. Pages: Welcome, Language (tabs Switch,
  How to use it, FAQ), What's new. Question, progress, success and error share one pop-up card.
- **A new tool** = a new side menu entry, its page with the same three tabs, its texts and FAQ in `Content.cs`, its engine in its own file.
- **Old pop-up:** F2 in the question pop-up switches between the new and the old design (`SwitchQuestionDesign`). Remove the loser
  once the operator picks.
- **Scenes:** `Scenes.xaml` draws on a 640 x 360 canvas, `Scenes.cs` moves it with one storyboard per scene. `Seek` freezes any moment.
- **Logo animation:** `Prism.cs` draws every frame from `Time`. A test compares its last frame with the real logo.
- **Build:** `build.ps1` compiles with the in-box `csc`. Fonts and flags go into `<assembly>.g.resources`, which WPF needs to find them.
- **Settings:** only the last seen version, in `HKCU\Software\ElectronicTools`.
- **Tests:** `tests/Tests.cs` (engine), `tests/WindowTests.cs` (the real window), `tests/Art.cs` (icon, guide pictures, videos).
  `-Shots <folder>` saves a picture of every screen.
