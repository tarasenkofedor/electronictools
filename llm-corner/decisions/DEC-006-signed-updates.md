# DEC-006 — The app updates itself, with our own signature

**Status:** ACCEPTED
**Date:** 2026-12-08
**Decision by:** the operator

## Context
Most players never come back to a download page, so a bug would stay on their PCs. An updater for an app that runs as administrator is also
the best way to harm everybody at once, and a broken updater can't be repaired by an update.

## Decision
- Once per start and on a button, the app reads `update.txt` from the newest GitHub release: version, size, SHA-256 and our RSA-3072 signature.
  Without a valid signature nothing happens, even if somebody takes over the GitHub account.
- Two keys, both password-protected, never in the repo: the release key on the operator's PC, the recovery key somewhere else.
- The new exe is downloaded into memory, checked, tried out with `--check` in a folder only administrators can open, and then replaces the
  old one in one step. Until that step nothing is changed, and there is always a complete exe. Where hard
  links don't exist (OneDrive, exFAT), the old exe steps aside for a moment instead, and comes back after an error.
- It never starts anything as administrator by itself: after an update it closes and opens the new version as the user of
  the desktop, so Windows asks as always.
- No GitHub API: its 60 requests per hour and address fail behind a VPN.

## Consequences
C6 changed, C11 and C12 are new. The operator types a password for every release. Not covered: somebody with the GitHub account could hide new
versions, and other programs can replace an exe in Downloads, as with every portable app. Plan and reviews: PLAN-001.
