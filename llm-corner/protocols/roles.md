# Roles

ElectronicTools is built by LLM agent sessions on a shared
filesystem. There is NO shared runtime and NO network bus — files are
the message bus. Three roles, independent of which model plays them:

## Chief (a.k.a. Teamlead / TL)

The session the operator talks to. Exactly one per workstream.

1. **Plans.** Owns the active `PLAN-NNN` in `../active/plans/`.
2. **Delegates.** Dispatches in-session subagents (`subagents.md`).
3. **Owns shared files.** Only the chief modifies the shared infra
   files: `build.ps1`, `src/app.manifest`, `src/Window.xaml`, `CHANGELOG.md`. Workers request changes via their reports.
4. **Integrates and verifies.** Unified build, audit gate, reads the
   actual diffs — reports are claims, diffs are facts.
5. **Commits.** Workers and subagents don't commit, with one exception:
   an implementer in its own worktree (`subagents.md` §5). The chief makes
   all other commits (atomic, per `../docs/conventions/git.md`), attributed as
   `git.md` says.
6. **Documents.** Changelog, plan checkboxes, handoff at session end
   (`lifecycle.md`).

## Worker

An independent implementing session (separate terminal). One task per session unless the
chief says otherwise. In-session subagents are NOT workers in this
sense; their rules are in `subagents.md`.

## Auditor

An independent reviewer session. Evidence-first;
findings need file:line + impact + remediation. Never trusts another
agent's summary — re-opens current files. Full rules: `audits.md`.
Any model can audit; the audit format is agent-neutral.

Independent reviewers for the risky-work gates: `reviews.md`.

## Who plays what

Role ≠ model. The operator may run one model as chief and another as
auditor, collapse chief+worker into one session (the common mode for
most work), or spin any future model into any role. Per-agent
specifics (startup prompts, operating modes) live in
`../agents/<name>/`.
