# AGENTS.md — ElectronicTools Entry Shim (non-Claude agents)

A free, unofficial Windows toolkit for games from the EA app. C# 5 / .NET Framework WPF, one exe, no packages, public
on GitHub (MIT). People run it as administrator, so treat every change as production.

**Gain project context from `llm-corner/README.md`**, the single router for everything: boot sequence, conventions,
contracts, architecture, design, releases, current state. Do this before any task. All facts live there, not here (DEC-001).

Your workspace is `llm-corner/agents/<you>/`. If you have none yet, follow `llm-corner/protocols/new-agent.md`.

## Hard invariants (apply even if you read nothing else)

1. **Never commit, push, merge or release automatically.** The repo is public: a push is published at once, and a release
   is what people download and run. Stop after verification and ask, unless the operator asked for it in the current task.
2. **Gate before any work and before every commit:** `pwsh -File build.ps1 -Test`, all PASS. Before handing over an exe, also
   build it and open it once (`llm-corner/docs/conventions/audit-gate.md`).
3. **Never commit personal data or secrets:** no names, emails, local paths, screenshots with private content, crash dumps.
4. **Never work around a licence, ownership or anti-cheat check, and never change files in a game's
   install folder.** A game's own settings file may be changed, with backup and undo.
5. **Never look official.** No EA logo, no EA artwork as our own, always "unofficial" where people first see the name.
