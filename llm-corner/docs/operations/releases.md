# Releases

A release is an exe people run as administrator, and installed copies offer it to their users by themselves. Only with the operator's OK for that release.

1. Version: raise it in `src/MainWindow.cs` (two attributes) and `src/app.manifest`; add it on top of `CHANGELOG.md` in words players understand, and
   as `news.<version>` in every `src/text` file except English.
2. Gate and launch check (`../conventions/audit-gate.md`). Merge to `main` and push.
3. If `Updater.cs`, `Desktop.cs` or `Program.Main` changed: the operator does one real update as administrator with `pwsh -File tests/real-update.ps1`.
4. **The operator** runs this in their own terminal and types the password of the release key:
   ```sh
   pwsh -File release.ps1
   ```
   It checks, tests, builds, scans, signs, publishes a draft, compares the files, makes it public and compares again. `-DryRun` publishes nothing.
   If it stops at "make it public", look at the releases page first: if only a draft is there, delete the draft and run it again.
5. With the operator's VPN on: `pwsh -File tests/real-update.ps1 -GitHub` opens an old version of the same code. Update it to the new release for real, before telling anyone.
6. README: screenshots and the "Tested with" table still true?

Never replace a file of a published release and never delete the newest one; make a new version. If a release is bad, publish a higher version with the fix.
Installed copies never go back to a lower version. Never tell people to turn off their antivirus.

## The keys
- `release.ps1 -NewKeys` made them once. Private halves: `~/.electronictools/release-key.pem` on the operator's PC, `recovery-key.pem` away from it, both with a password. Agents never read, copy
  or ask for the files or passwords.
- **If the release key is lost or stolen (the bridge):** say this happens before 2.8.
  1. 2.8 gets two new public keys and reads `update2.txt`.
  2. Its release carries `update.txt` signed with the **old recovery key**, and `update2.txt` signed with the new release key. Both describe 2.8.
  3. Put that `update.txt` into `docs/operations/bridge/` here. `release.ps1` adds it to every later release, so old copies go to 2.8 first and then to the newest.
  4. Signing with the recovery key isn't in `release.ps1` yet; build and test it with the two-hop test in `tests/UpdateTests.cs`.
