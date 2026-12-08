# Security Baseline

**What could go wrong:** the app runs as administrator. A bug, a planted backup file or a fake download could harm someone's PC.

- **Least change:** existing `Locale` values of one game and one record file. Language codes and ids are checked against strict patterns.
- **Backups:** only administrators can open the folder; a linked or foreign-owned folder is refused; the copy is checked before anything changes.
- **No data collected, no background service, no autostart.** Online only for its own updates, with a switch to turn the search off.
- **Updates (DEC-006):** signed with our key, checked in memory, tried out in a locked folder, swapped in one step, never started as administrator by the app. Links and the new
  version open with the rights of the desktop's user, or not at all (`src/Desktop.cs`).
- **Keys:** two, password-protected, outside the repo, the second one away from the PC (`../operations/releases.md`).
- **Downloads:** only from this repo's releases, with a SHA256. The exe has no Windows certificate (accepted: it costs money; SignPath Foundation may offer one for free, see the backlog).
- **Repo:** public. No personal data, no files from a real PC, commits with a noreply address.
- **Reports:** GitHub private vulnerability reporting (`SECURITY.md`).

Accepted: antivirus programs may warn about a new unsigned exe.
