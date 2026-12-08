# Dev Flow

The steps EVERY change follows. Skipping one is the #1 cause of
"it worked in the tests but not in the exe" debugging sessions.

## 0. Gate-in

Run the audit gate (`audit-gate.md`) BEFORE you start work. If main
isn't green, you're about to add changes to a broken base. Fix main
first.

## 1. Understand

- Re-read the relevant `docs/architecture/` file. Code can shift;
  the doc may have shifted too.
- Check `docs/reference/gotchas.md` for the symptom or area.
- Grep `history/changelog/` for recent related entries.

## 2. Plan (if non-trivial)

A change spanning >1 commit OR touching contracts OR introducing
new patterns gets a PLAN file in `active/plans/`. Template at
`../../templates/plan.md`. Operator reviews the plan before code
lands.

- **Risky change?** The plan needs a 9.5 from an independent reviewer
  first (`../../protocols/reviews.md`).
- **Visible change?** Mockup first (`code.md`, Frontend). Build after
  he picks.

## 3. Implement

- Work on a branch, never on the default branch (`git.md`).
- Atomic commits per `git.md`.
- For each commit: code + tests + changelog row + the architecture doc if
  its behaviour or a contract changed.

## 4. Verify

- Audit gate after every commit (not just at the end).
- For UI / runtime behaviour: exercise the REAL click-path end-to-end,
  including the side effect (the record changes state, the message
  actually goes out). Build passing is NECESSARY but not SUFFICIENT —
  never report a feature done while it's built-but-unwired
  (`code.md`, Deliverables).
- For a bug: reproduce it first, then show it gone with the same
  check, before and after.

## 5. Ship

PR → review → the operator's OK → merge → verify, per
`../operations/releases.md`. Risky code gets its independent review
before the release.

## 6. Close out

End-of-session checklist at `protocols/lifecycle.md`. The high
points:
- Write the handoff.
- Archive shipped plans → `history/plans/`.
- Sweep your inbox; reply to anything that's been sitting.
- Log to the monthly changelog file.
- Write any DEC for cross-cutting decisions.

## Per-commit checklist

- [ ] Feature works (gate green, real path exercised — side effect
      included)
- [ ] Audit gate clean
- [ ] Tagged changelog entry added
- [ ] Architecture doc updated if behaviour changed; `contracts.md` if
      a contract changed
- [ ] Decision record written if a significant choice was made
- [ ] Plan task marked complete
- [ ] No secrets in staged files
- [ ] Commit message follows `git.md` format

## When NOT to do something

- Don't add features / refactor / abstract beyond what the task
  requires. A bug fix doesn't need surrounding cleanup; a one-shot
  doesn't need a helper. Three similar lines is better than a
  premature abstraction.
- Don't add error handling, fallbacks, or validation for scenarios
  that can't happen. Trust internal code and framework guarantees.
  Validate at system boundaries only.
- Don't introduce feature flags or backwards-compatibility shims
  when you can just change the code.
- Don't write WHAT comments. Names already do that. Comments
  explain WHY — invariants, surprises, workarounds for specific
  bugs. If the code is obvious without the comment, delete it.
