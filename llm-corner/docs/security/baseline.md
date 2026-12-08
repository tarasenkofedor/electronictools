# Security Baseline

**What could go wrong:** the app runs as administrator. A bug, a planted backup file or a fake download could harm someone's PC.

- **Least change:** existing `Locale` values of one game and one record file. Language codes and ids are checked against strict patterns.
- **Backups:** only administrators can open the folder; a linked or foreign-owned folder is refused; the copy is checked before anything changes.
- **No network, no data collected, no background service, no autostart.**
- **Downloads:** only from this repo's releases, with a SHA256. The exe is not signed (accepted risk: a certificate costs money).
- **Repo:** public. No personal data, no files from a real PC, commits with a noreply address.
- **Reports:** GitHub private vulnerability reporting (`SECURITY.md`).

Accepted: antivirus programs may warn about a new unsigned exe.
