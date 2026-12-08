# 2026-12-08 — Ten languages and signed updates

Author: Claude (Opus 5.5)
Commits: `45a253c` (v2.6, PR #1), `b534080` (v2.7, PR #2)

## State of the world

The app speaks ten languages, has Settings and About, and updates itself from GitHub with our own signature (DEC-006, DEC-007). v2.6 is public. Its links and its
reopening after an update didn't work as administrator; v2.7 (`b534080`) fixes that and is public too. The operator publishes with `release.ps1` and the password of the release key.
From 2.6 on, installed copies depend on contract C11.

## Shipped

- 2.6: first page with the list of languages, Settings, About, GitHub slide, updater, click protection, `release.ps1`, `tests/real-update.ps1`
- 2.7: links through the Windows desktop, automatic reopening, copy button, no longer needs .NET 4.7.1 to start (read, not tried)

## Open / deferred

- `../../active/backlog.md`: OneDrive desktop, standard account, Windows certificate, question pop-up, final logo, display fixer

## Waiting on the operator

- A look at the Russian texts. Is the EA app's button «Играть»? Its files say «Играйте»

## Landmines for the next session

- Agents never read the key files or ask for the passwords. The recovery key is on a USB stick of the operator
- Code that only runs as administrator isn't covered by the tests. Ask the operator for one real run (`../../docs/operations/releases.md`, step 3)
- XAML is loaded at runtime: a property that is newer than .NET 4.6.2 stops the app from starting on older Windows 10 versions

## Verification record

All automatic checks pass. The operator updated test builds as administrator, also from the real GitHub, and the files of v2.7 were
downloaded and compared. Not verified: Windows 10, other antivirus programs, OneDrive, a
standard account.
