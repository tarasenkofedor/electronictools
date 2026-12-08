# llm-corner — Single Source of Truth for All Agents

You are an LLM agent on **ElectronicTools**: a free, unofficial Windows toolkit for games
from the EA app. The first tool switches a game's language when the EA app only offers one. More tools follow. The repo is
called `electronictoolkit`.

**Stack:** C# 5 and WPF on .NET Framework 4.x, built with the compiler that ships with Windows. No packages, no server.

This directory is the ONLY routing table. Every fact lives in
exactly one file here; if two docs disagree, that's a P1 defect —
fix it (`docs/conventions/docs-style.md`).

## Boot sequence — "gain project context from llm-corner"

Read in order (≈10 min; steps 5–7 are per-task):

1. **This file** — you're here.
2. `docs/conventions/mindset.md` — operating standards + **hard
   invariants** (the absolute never-do rules).
3. `docs/conventions/contracts.md` — system contracts C1–CN.
4. `history/handoffs/INDEX.md` — read the TOP entry (latest session
   state), then open that handoff file.
5. `active/plans/` + `active/backlog.md` — what's in flight + known-open.
6. `agents/<you>/inbox/` — anything waiting on you (and skim
   `agents/<you>/notes/` if you keep any).
7. `git log --oneline -10`. For a code task, also the subsystem's file
   via `docs/architecture/README.md`.
8. Before touching code: run the gate — `pwsh -File build.ps1 -Test`.

Local only, not in git: `../design-lab/` (all logo and animation experiments, with their own briefs).

Working multi-agent? Also read your role in `protocols/roles.md` and
your corner `agents/<you>/README.md`.

## Routing table — "I need X"

| You need... | Read... |
|---|---|
| What the product is / who uses it | `docs/product/overview.md` |
| How a subsystem works | `docs/architecture/README.md` → subsystem file |
| Sharp edges / "this symptom looks familiar" | `docs/reference/gotchas.md` |
| **How it must look, move and sound** | `docs/conventions/design.md` |
| **Ideas for the next tools** | `docs/product/ideas.md` |
| **Making a release** | `docs/operations/releases.md` |
| What you can drive directly + boundaries | `docs/operations/capabilities.md` |
| A bug was reported — first move | `docs/operations/log-playbook.md` |
| Code style | `docs/conventions/code.md` |
| Commit format / git safety | `docs/conventions/git.md` |
| The steps every change follows | `docs/conventions/dev-flow.md` |
| Pre-commit quality gate | `docs/conventions/audit-gate.md` |
| Where a new doc/file belongs | `docs/conventions/docs-style.md` |
| Security posture | `docs/security/baseline.md` |
| WHY a past choice was made / changing a contract | `decisions/INDEX.md` |
| **What was done to a host or service, and past failures** | `history/incidents/INDEX.md` ("By system element"), before changing an element listed there |
| **Risky change: plan score and code review gates** | `protocols/reviews.md` |
| "Use subagents" — parallelizing work | `protocols/subagents.md` |
| Messaging another agent / cross-repo | `protocols/messaging.md` |
| Requesting/performing an audit | `protocols/audits.md` |
| Ending a session | `protocols/lifecycle.md` (mandatory checklist) |
| What changed in subsystem X | `grep "\[x\]" history/changelog/*.md` (`history/changelog/README.md`) |
| Blank artifact to fill in | `templates/` |
| Your inbox / your personal notes | `agents/<you>/inbox/` / `agents/<you>/notes/` |
| Starting a peer agent | `agents/<name>/prompts/` |
| **Onboarding a brand-new LLM agent** | `protocols/new-agent.md` (mandatory checklist) |
| Operator-supplied specs, guides, mockups | `../user-corner/README.md` |

## Layout (lifecycle × content type)

```
docs/        evergreen truth — current state only, one topic per file
protocols/   how agents coordinate (roles, subagents, reviews, messaging,
             audits, lifecycle, new-agent)
decisions/   DEC-NNN ADRs — append-only WHY log
templates/   blank artifacts (plan, handoff, decision, incident, tasks,
             briefs, audit request)
active/      shared in-flight work: plans/ (≤2), backlog.md
history/     append-only archive — never boot-read (history/README.md)
agents/      per-agent workspaces: inbox/ + notes/ + prompts/ + operating
             mode (facts live in docs/; structure contract in agents/README.md)
```

Writers' rules: filing/naming/atomicity → `docs/conventions/docs-style.md`;
archiving triggers → `protocols/lifecycle.md`.
