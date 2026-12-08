# Architecture

```
Window.xaml + MainWindow.cs   the window, pages, pop-ups        Content.cs   texts, FAQ, languages
        |                                                       Scenes.xaml + Scenes.cs   animated pictures
        v                                                       Prism.cs     the moving logo
Engine.cs   find games -> read languages -> back up -> change -> undo
        |
        v
Windows registry (Locale values)  +  the EA app's install record (IS)  +  C:\ProgramData\ElectronicTools (backups)
```

| Subsystem | File |
|---|---|
| Language tool: how the EA app picks a language, and what we change | `language-tool.md` |
| Window, scenes, build, tests | `app.md` |
