# INC-NNN — <what broke, stated as the root cause, not the symptom>

Status: OPEN | MITIGATED | RESOLVED (YYYY-MM-DD)
Window: <first bad moment UTC> → <recovery UTC> (<duration>); customer impact: <who, what>
Author: <agent + model> (operator involvement: requested / granted access / did steps X)
Touched: <every system element changed, e.g. `prod-host` reverse proxy, app `.env`>
Related: <DEC-NNN, handoffs, PRs>

## Symptoms (what people saw)

<The alerts, complaints and graphs that started the investigation, with
timestamps. Quote alert titles exactly, so a future grep for the same
symptom lands here.>

## Investigation (how the cause was found)

<The path, in order: each hypothesis, the command or evidence that
confirmed or killed it, and the dead ends. Future agents reuse the
method, not just the answer. Mark wrong turns as wrong, so nobody
repeats them.>

## Root cause

<The mechanism, end to end, with the evidence (log lines, files, pcaps,
IoCs). Separate the root cause from what made it worse.>

## What was changed, and why

| Element | Change | Why | Backup / rollback |
|---|---|---|---|
| <host: service/file> | <exact change> | <reason> | <backup path or revert step> |

## What was deliberately NOT done

<Things a reader might expect, and why they were skipped: data kept,
services left alone, operator constraints ("do not delete DB records").>

## Verification

<What was exercised after the fix, with numbers and times. Say plainly
what was NOT verified.>

## Follow-ups

- <item → where it is tracked (backlog line, PR, DEC)>

## Lessons

<Rules the next agent should apply. Promote anything routinely needed
to `../docs/reference/gotchas.md` or a DEC; this file is never
boot-read.>

---
After writing: add a row at the TOP of `../history/incidents/INDEX.md`,
and update its "By system element" table for every element in Touched.
