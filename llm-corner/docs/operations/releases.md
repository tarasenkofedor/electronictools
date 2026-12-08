# Releases

A release is an exe people run as administrator. Only with the operator's OK for that release.

1. Version: raise it in `src/MainWindow.cs` (two attributes) and `src/app.manifest`; add it on top of `CHANGELOG.md` in words
   players understand.
2. Gate and launch check (`../conventions/audit-gate.md`). Build from a clean, committed tree.
3. Tag and publish:
   ```sh
   gh release create vX.Y dist/ElectronicTools.exe dist/SHA256.txt --title "ElectronicTools X.Y" --notes-file <notes>
   ```
   Use `--prerelease` if the engine changed and nobody has made a real change and undo with that build yet.
4. Download the exe from the release page and compare its SHA256 with `SHA256.txt`.
5. README: screenshots and the "Tested with" table still true?

Never replace the file of a published release; make a new version. If a release is bad, mark it as pre-release, say why in its
notes, and publish a fix.

The exe is not signed, so Windows SmartScreen warns. Never tell people to turn off their antivirus.
