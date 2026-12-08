# 2026-12-08 — First public release

Author: Claude (Opus 5.5)
Commits: the first commit of this repository; release v2.5

## State of the world

ElectronicTools 2.5 exists as a tested exe and an open-source repository. It has one tool, the language switcher, which the operator
has used for real on Dead Space 3 (also with a 2.x version). Design, texts and structure are approved. The logo "Prism" is the interim
logo; its liquid animation follows the operator's own four steps. The project moved here from a private working folder; this
repository is now the only place to work on it.

## Shipped

- Language tool with backup, undo, live status, animated steps, FAQ, What's new, Welcome intro
- Liquid logo animation (`src/Prism.cs`), lists aligned under their fields
- README, licence (MIT), contribution and issue forms, llm-corner

## Open / deferred

- Everything in `../../active/backlog.md`. Ideas: `../../docs/product/ideas.md`.

## Waiting on the operator

- Which logo animation stays: number 1 of `design-lab/motion/liquid` is in the app; other versions are in `design-lab/motion/liquid` and
  `design-lab/motion/own` (open `index.html`).
- Which question pop-up stays (F2 toggles old and new).
- Go for the display fixer.
- The final logo.

## Landmines for the next session

- `design-lab/` and `dist/` are not in git. The lab exists only on the operator's PC.
- Read `../../docs/reference/gotchas.md` before starting any browser from a script.
- C# 5: newer syntax doesn't compile.

## Verification record

All tests pass. The 2.5 exe was opened without admin rights and every page was looked at. The operator confirmed a real language change
with a 2.x version. Not verified: Windows 10, a real change with exactly 2.5 (the engine is unchanged since 2.2).
