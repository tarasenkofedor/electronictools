# Code Style

- **C# 5 only.** The compiler that ships with Windows (`csc` 4.x) knows no `$""`, `?.`, `nameof`, `=>` members or `out var`.
- WPF XAML is loaded at runtime with `XamlReader` from embedded resources: no code-behind, no `x:Class`, no event attributes.
  Elements are found by name (`Get<T>("Name")`).
- Short code over clever code. Comments say why, not what. No helper for a single use.
- User-facing errors are `UserError` with a plain sentence and, if true, "Nothing was changed." Never swallow an unexpected error.
- Everything that touches the PC goes through `Config`, so tests run on a fake registry key and a temp folder.
- Every text lives in `src/text`, in all ten languages, never in code or XAML.
- Never block the window: work runs in the background with progress, buttons lock while it runs.
- Every control works with the keyboard and has a name for screen readers.

Look, motion and wording: `design.md`.
