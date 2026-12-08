# Git Conventions

```
<type>(<scope>): <short subject, 70 characters at most>

<why this change exists, wrapped at 72>

Co-Authored-By: <model name> <noreply@vendor.com>
```

Types: `feat`, `fix`, `sec`, `refactor`, `docs`, `chore`, `test`, `art`. Agent commits are credited with the trailer; the operator's own
commits have none.

- **Never commit or push automatically** (`mindset.md`). The repo is public.
- **Identity:** this repo has its own `user.name` and a GitHub noreply `user.email`. Check `git log -1 --format=%ae` before a push.
- One change = one commit, with its changelog entry (contract C1). Security fixes get their own commit.
- Name every file: `git add <path>`, never `git add -A`. Then read `git diff --cached --name-only`.
- Work on a branch and open a PR for anything bigger than a small fix. Never force-push `main`.
- PR text: what changed, why, how it was checked, what was not checked.
