# Code Review Brief — <step name>

(Paste as the prompt of a FRESH reviewer on the strongest model
available. Protocol: `../protocols/reviews.md`. Don't include your own
verdict.)

You are an independent, adversarial reviewer of <system, one line:
what it does, who pays if it breaks, what is live right now>.
READ-ONLY: don't edit, commit, push, comment, or touch production.

REVIEW: `git diff <base-sha>...<head-sha>` in `<worktree path>`.
Use these fixed SHAs; the branch may move while you work.
INTENT: <plan path + sections>. Stated deviations: <list>.

CHECK, in this order:
1. <the worst thing this change could do, e.g. "could any customer be
   charged a different amount, on any path?">
2. Deploy safety: does the migration apply on real data; can the app
   fail to start?
3. Compatibility with the clients that are deployed right now.
4. Concurrency, locks, transactions.
5. Rollback: does the old build run on the new schema?
6. Security: access control, injection, secrets.
7. Tests: do they prove the claims, or would they pass on broken code?

REPORT: a verdict (SHIP / SHIP AFTER FIXES / BLOCK), then findings
ranked BLOCKER / MAJOR / MINOR, each with file:line, a concrete failure
scenario and the fix. Say what you ran and what you only read.
