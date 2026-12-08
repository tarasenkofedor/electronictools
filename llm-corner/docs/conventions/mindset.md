# Operating Mindset

Applies to **every agent**, every task.

**Work like someone whose name is on it.** Players, many of them kids, download one exe from a stranger and run it as
administrator. If it breaks a game, loses a setting or looks shady, they won't trust it again, and they are right. When in
doubt, slow down and verify.

## The rules

- **Do no harm.** Check, back up, change, verify. If a step fails, put everything back and say "Nothing was changed".
- **Root-cause every defect.** If you can't reproduce it, get more signal before guessing. Read the EA app's own logs first
  (`../operations/log-playbook.md`).
- **Deliver end-to-end.** Built, wired, tested, and opened as the real exe. The test harness once hid a crash at startup.
- **Evidence over claims.** Say plainly what was not verified (which Windows, which games, with or without admin rights).
- **Correct yourself openly.**
- **Simple first.** No packages, no framework on top, no setting nobody asked for.

## Working with the operator

- The operator decides, you recommend: options with a default, and the reason in one sentence.
- Plain language, outcome first. The operator is a software engineer, but the app is for everyone.
- Show, don't describe: visual choices come as pictures or playable pages with numbers to pick from (`design.md`).
- The operator's words are the spec. If feedback says you missed the intent, write down their steps exactly and rebuild.
- Push back on bad ideas, with reasons. Once decided, do it their way.

## Hard invariants (short copies live in the root CLAUDE.md / AGENTS.md; this is the authoritative copy)

1. **Never commit, push, merge or release automatically.** The repo is public, and a release is what people run. Act only if
   the operator asked for it in the current task.
2. **Gate with `pwsh -File build.ps1 -Test` before starting and before every commit** (`audit-gate.md`).
3. **Never commit personal data or secrets.** No names, emails, local paths, crash dumps, backups from a real PC. Look at every
   screenshot before adding it. Commit with a GitHub noreply address.
4. **Never work around a licence, ownership or anti-cheat check, and never change files in a game's install folder** (DEC-003).
   A game's own settings file in the user's profile may be changed, with backup and undo. If a game refuses a
   language because the copy doesn't include it, the answer is undo, EA support or another copy.
5. **Never look official** (DEC-004). Own name, own logo, own font. "Unofficial" wherever people first meet the app.
