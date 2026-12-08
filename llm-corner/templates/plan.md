# PLAN-NNN — <title>

**Status:** DRAFT | ACTIVE | SHIPPED YYYY-MM-DD | SUPERSEDED by PLAN-MMM
**Owner:** <chief agent>
**Review:** <not needed, or "review N: 9.x, <link>" — risky plans need
≥ 9.5 before building (`../protocols/reviews.md`)>
**Commit cadence:** <e.g. "one commit per phase, operator pre-approved"
or "ask before each commit"> — agreed with the operator up front.

## 0. TL;DR

<2-4 sentences: the change, the why, the shape of the work.>

## 1. Context

<What exists now, what's wrong/missing. Link architecture docs and
DECs instead of restating them.>

## 2. Design

<The decision-shape work, settled BEFORE implementation. If a choice
here is significant, it gets a DEC file and a link.>

## 3. Phases

### Phase A — <name>
- [ ] <task — specific enough that a cold subagent could take it>
- Files: <owned paths>
- Verify: <how>

### Phase B — ...

## 4. Subagent split (if parallelizing)

<OWNED/READ-ONLY/FORBIDDEN per unit, per protocols/subagents.md — or
"solo session" and why.>

## 5. Decisions for the operator

<Numbered, one plain line each, with the recommended default in bold.
Only what is genuinely his. "None" is fine.>

## 6. Rollout, checks, rollback

<Per `../docs/operations/releases.md`: the order of deploys; read-only
prod checks before and after, each with the expected answer and what
stops the deploy; how each step rolls back, and what must be reverted
first.>

## 7. Risks

<What could go wrong; how a phase reverts (one feature = one commit
makes this cheap).>

## 8. Doc impact

<Which evergreen docs/contracts this will touch — updated in the same
commits, per contract C1.>

---
On completion: set final Status, run the session-close checklist
(`../protocols/lifecycle.md`) — archive to `../history/plans/` + INDEX
row; deferred items → `../active/backlog.md`.
