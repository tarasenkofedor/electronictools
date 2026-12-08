# Audit Gate

## Before every commit

```sh
pwsh -File build.ps1 -Test      # must end with "All tests passed"
git diff --cached --name-only   # only files you meant to commit
git grep -nIiE "c:\\\\users|@gmail|@outlook" -- ':!llm-corner/docs/conventions/audit-gate.md'   # must print nothing
```

The tests run the engine on a fake registry key and a temp folder, the updater against a fake GitHub on this PC, then
drive the real window in all ten languages. They need a signed-in desktop, no admin rights, and about four minutes. Nothing goes online.

## Before handing over or releasing an exe

1. `pwsh -File build.ps1`
2. Open `dist/ElectronicTools.exe` itself. Without the admin question:
   `$env:__COMPAT_LAYER = 'RunAsInvoker'; Start-Process dist/ElectronicTools.exe` (it can look, but not change anything).
3. After a change to `Engine.cs` or any code that changes something on the PC: one real change and one undo, with admin rights, by the operator.
4. If the window, steps or logo changed: `pwsh -File build.ps1 -Test -Art` (needs ffmpeg) and look at the pictures.

If the build says the exe is in use, the operator has it open: don't close it for them.

There is no CI yet (`../../active/backlog.md`).
