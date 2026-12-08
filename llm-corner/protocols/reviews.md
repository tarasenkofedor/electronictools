# Reviews — The Two Independent Gates

An author can't see their own blind spots, and an agent handed a
conclusion tends to confirm it. Anything risky passes two gates, each
run by a reviewer that did NOT write the work, on the strongest model
available (in Claude Code: a fresh subagent with a `model` override).

## What counts as risky

Registry writes, deleting or restoring files, undo, anything that runs
as administrator, anything that changes a contract or is hard to undo. Everything else needs the normal
gate and a diff read by the chief (the lead session, `roles.md`), not this file.

## Gate 1 — the plan, before any code

1. Write the plan (`../templates/plan.md`) with `file:line` evidence
   for every claim about today's behaviour.
2. A fresh reviewer checks it against the code and scores it 0–10,
   with findings ranked BLOCKER / MAJOR / MINOR.
3. Fix every finding, or record why one is rejected. Re-review.
4. **The bar is 9.5.** Don't start building below it.
5. Then the operator gets the decisions that are his: one plain line
   each, with a recommended default. File the reviews in
   `../history/audits/`.

## Gate 2 — the code, before each release

- Give the reviewer a **fixed commit range**, the plan section and the
  risks in priority order. Never give it your own verdict
  (`../templates/code-review-brief.md`).
- The verdict is SHIP / SHIP AFTER FIXES / BLOCK. BLOCKER and MAJOR
  findings are fixed before the release; MINOR ones are fixed or go to
  `../active/backlog.md`.
- Code added after the review is unreviewed. The chief reads that diff
  before it ships.

