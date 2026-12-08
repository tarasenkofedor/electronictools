# PLAN-001 — App languages, Settings, About and updates (2.6)

Status: SHIPPED 2026-12-08 in v2.6 (`45a253c`), links and reopening fixed in 2.7
Operator on 2026-12-08: the plan has to score at least 9.5, and the updater has to be at least of industry-standard quality. Ten languages and a signing key: agreed.
Asked by the operator on 2026-12-08: (1) a language picker for the app itself on the first start, with the same flags as the game list, and a
Settings tab; (2) a Welcome slide that shows the project is open and on GitHub, with a button; (3) About at the bottom of the menu: what the app
is, its version, a link to GitHub; (4) check for updates once per start and on a button in About, install updates, handle no internet and every
other failure with clear messages, and no button that can be spammed.

## 1. App languages
- English, Русский, Українська, Polski, Deutsch, Français, Español, Italiano, Português (Brasil), Türkçe. All have a flag in `src/flags`.
- One text file per language: `src/text/<code>.txt`, lines `key = text`, `\n` for a new line, `{0}` for values. Embedded in the exe. English is
  complete; a missing key falls back to English. `Words.Get(key, values)` reads them (`src/Words.cs`).
- Fixed texts in `Window.xaml` and `Scenes.xaml` become `{DynamicResource t.key}`. The texts live in `Application.Resources`, next to `Fast` and `Slow`, so scenes outside the
  window find them too.
- `Translate()` does the rest: it clears before it builds (guide, FAQ, news, help), attaches handlers only once, builds the detached guide scenes again, and keeps the
  selected game, language, page and slide. No restart; the page fades.
- Capitals, dates and times use the app language's culture (Turkish i/İ).
- Pop-up buttons use short labels ("Undo") that fit 190 px; a label that is still too long shrinks instead of being cut. The status title fits its 158 px the same way.
- `-Art` and the existing tests always run in English, set through the settings of `Config`.
- `Engine.cs` errors and steps use `Words` too. `CHANGELOG.md` stays English; `news.<version>` in the other files holds its translation.
- First start (no `Language` in the settings): a full page with ten flag tiles. The Windows language is preselected, one click picks and goes on.
  People who come from 2.5 see it once as well, without the intro. Settings has the same choice as a list.
- Values we can't decline (game and language names) are placed so that the sentence works with any name.
- Tests: same keys and placeholders in every file, the newest news in every file, every letter exists in Onest, no clipped text on any page.

## 2. Settings, About, Welcome slide
- Menu: Welcome, Language, What's new; at the bottom Settings and About (a dot on About when an update is waiting), then the EA app status.
- Settings: app language; "Look for updates when the app opens" (on by default).
- About: logo, name, version, what the app is, "unofficial", the update box, GitHub button and the address as text.
- New last Welcome slide "Open": a small drawn project window, and a real button "Open GitHub".
- The address is visible on the slide, and selectable in About. How links open: 3.6.

## 3. Updates

The bar is an established updater like Sparkle: signed metadata and file, keys that can be replaced, nothing changed before everything is checked,
no moment without a working program, Windows' normal permission question, clear messages, and an off switch.

### 3.1 What is published with a release
`ElectronicTools.exe`, `SHA256.txt` (for people) and `update.txt` (for the app), exactly these ASCII bytes, LF, no BOM, newline at the end:

    ElectronicTools update
    version 2.6
    size 533000
    sha256 <64 upper-case hex digits>
    signature <RSA-3072, PKCS#1 v1.5, SHA-256, base64, over the four lines above including their newlines>

- The regex in `Updater.Format` accepts nothing else. `Updater.Read` verifies the same bytes it parsed.
- **Two public keys** are built in; a signature from either counts. Both private keys are encrypted PKCS#8 files (AES-256, PBKDF2-SHA-256, 600,000 rounds) with a password that only the
  operator types. No DPAPI, no stored password, so nothing on the PC can sign without the operator typing the password.
  - *Release key:* a file on the operator's PC, outside the repo. The password is typed once per release.
  - *Recovery key:* a file that is kept off the PC, for the case that the release key or its password is lost or stolen.
- **Changing keys without leaving anyone behind (the bridge):** say 2.7 brings new keys. Its `update.txt` is signed with the old recovery key. 2.7 and later read `update2.txt`, signed with the
  new release key. The 2.7 release carries both files; every later release carries its own `update2.txt` and the unchanged 2.7 `update.txt`. `release.ps1` refuses to publish if either is missing. Old copies go to 2.7 first (the exe's address comes from the signed version) and from there to the newest.
- The operator creates both with `release.ps1 -NewKeys` in their own terminal. The script prints only the public halves.
- Address, test key and limits are compile-time values in `UpdateConfig`. The released exe reads them from no argument, file, registry or environment.

### 3.2 release.ps1
Refuses unless: PowerShell 7, clean tree, on `main`, pushed, the version is new (no tag or release with it, higher than the latest), `CHANGELOG.md`, manifest and
assembly agree. Runs the tests, builds, runs the built exe with `--check`, signs, reads `update.txt` back **with the built exe's own `Updater.Read`** (in
Windows PowerShell, same .NET Framework as the app), scans the exe with Microsoft Defender, creates the release as a **draft** with all three files, and publishes it
only after the files of the draft were downloaded and compared, so `latest` never points at a release without a good `update.txt`. Then it compares them again from the public address.
The operator starts it in their own terminal, because it asks for the key's password. If `update.txt` bridge files exist in `llm-corner/docs/operations/bridge/`, it adds them.

### 3.3 Looking for a version
- `GET https://github.com/tarasenkofedor/electronictools/releases/latest/download/update.txt`. No GitHub API (60 requests per hour and address fails behind VPNs).
  User agent `ElectronicTools`, nothing about the user, PC or games. TLS 1.2. System proxy, but **no automatic Windows sign-in** for it.
- One overall timer (20 s) with `Abort()`, at most 4 KB, final address must be https.
- If the exe on disk is already newer than the running one (another open copy updated it), the state is "installed" and nothing is searched or installed.
- Only a higher version than our own counts (`2.10` > `2.9`), so old signed files can't bring anyone back.
- Once per start, in the background, after `Win.Loaded`, only if the setting is on. Problems stay quiet there; About shows them.
- The button: disabled while a search runs and for 10 s after it. `Updater.Check` itself allows one request at a time.

### 3.4 Messages in About
| State | Title / text |
|---|---|
| never | Not checked yet |
| checking | Looking for a new version |
| newest | You have the newest version. Checked at 18:30. |
| found | Version X is here. You have version Y. + "Update now" |
| installed | Version X is installed. Close the app and open it again to use it. |
| offline | No connection to GitHub. Check your internet connection and try again. Some networks block GitHub. |
| trouble (any HTTP error, also 404) | GitHub has a problem. Try again in a few minutes. |
| insecure (certificate, TLS, proxy sign-in) | No secure connection. Check the date and time on your PC. Public Wi-Fi, an antivirus or a school network can also block it. |
| strange (wrong format, signature, too long) | That wasn't the real update page. The answer was ignored. If you use public Wi-Fi, sign in with your browser first. |

After "strange" or a damaged download the app never offers a page to download from.

### 3.5 Installing
1. Start search finds a version and nothing else is open (no first page, intro or pop-up): "Update now / Later". Later is remembered for that version; the dot
   and About stay. `OfferUpdate` is only called when `active` is false.
2. **Can it be replaced here?** Try a hard link to the running exe and remove it again, and check that the exe isn't read-only. If not (exFAT, some shares, cloud folders): say so and offer
   the page, before anything is downloaded.
3. **Download into memory** (signed size, at most 50 MB) with progress and Cancel. Stop after 30 s without data, or 10 minutes in total. Check size and SHA-256. Closing the app or losing
   the connection changes nothing.
4. **Trial:** create a fresh `%ProgramData%\ElectronicTools-<32 hex>` with a random name, owned by and only open to administrators and SYSTEM **in the same call**, and stop if it exists. Write the checked bytes
   there and start them with `--check` (`UseShellExecute=false`, that folder as the working directory). Wait up to 30 s for exit code 0, then delete the folder. `--check` goes through the real
   `Main` and `Application.Run`, shows the real window off-screen without activation, ends after `ContentRendered`, writes and searches nothing, shows no message box, and returns 1 on any
   exception. If the trial fails: nothing was changed; the pop-up offers the page (the signature was good), and this version isn't offered again at the start.
5. **Replace without a gap:** write `<exe>.<8 hex>.new` with `CreateNew` and `Flush(true)`, `CreateHardLink(<exe>.<8 hex>.old, <exe>)`, `MoveFileEx(new, exe, REPLACE_EXISTING | WRITE_THROUGH)`. The name always points
   at a complete program. "Access denied" and "in use" are tried again for 5 s (antivirus). If it still fails, both helper files are removed, nothing is changed, and the pop-up offers the page.
   - A `Local\` mutex allows one replacement or clean-up at a time; a mutex we can't open counts as busy. If the file on disk already has the signed hash or a higher version than the running one, this step is done.
6. "Version X is installed. Open again / Later". **Open again** starts it as the user of the desktop, not as administrator, so Windows asks as always. No silent
   elevation, so a swapped folder or a planted `.config` gains nothing it couldn't do before.
7. On every start, holding the mutex: delete files that match `<exe name>.<8 hex>.(old|new)` exactly, next to the exe, with retries for 10 s in the background; and leftover trial
   folders, never recursively: if the folder isn't a link, delete only `ElectronicTools.exe` in it, then the folder if it is empty. The end of step 4 deletes the same way.
8. The next start sees `UpdatedTo` = its own version and says "You now have version X / See what's new".
- The window can't be closed during steps 4 and 5. A language change and an update can't overlap (one pop-up at a time).
- Cut off at any point: 3 nothing on disk; 4 a leftover trial folder; 5 old or new exe, both complete; 6 new exe.

### 3.6 Opening pages and the new version as the desktop's user
`Desktop.Open(target)` (`src/Desktop.cs`): takes the token of the process that owns the shell window and starts `<Windows folder>\explorer.exe` with `CreateProcessWithTokenW`.
- Rights: `PROCESS_QUERY_LIMITED_INFORMATION`; `TOKEN_QUERY | TOKEN_DUPLICATE | TOKEN_ASSIGN_PRIMARY`, nothing more. `explorer.exe` with its full path as `lpApplicationName`, the target in quotes, the Windows folder as
  the current directory.
- That should work in the normal case (same user, without admin rights) and when a child's account used a parent's password (another user).
- **Never an elevated fallback.** If a call fails: for the exe, "Close the app and open it again"; for a page, a pop-up with the address. Only if this app itself runs without admin rights (tests), Explorer is started directly.
- Targets are only our constant address and our own exe path.

### 3.7 Kept simple on purpose
No delta updates, no silent background installs, no update service, no channels, no telemetry. Not protected: someone who controls the GitHub account can hide new
versions (not push bad ones); a program already running with the user's rights can replace an exe in Downloads, as with every portable app;
copies that haven't updated yet still trust a stolen release key until they cross the bridge. The exe isn't Authenticode-signed; apply to SignPath Foundation (free for open source) later (backlog).

## 4. No button can be spammed
- Link buttons: one click per 2 s. Check: above. Language tiles: first click wins. "Look again": one per second. Next and Back do no harm.
- A new pop-up ignores answers for 0.3 s (`CardPause`, 0 in most tests), so a double-click can't answer the next question. A held Enter or Space counts once.
- Tests click every button many times in a row and count what happened.

## 5. Contracts and decisions
- C6 becomes: the app goes online only to look for and download its own updates from this GitHub repo, and the user can turn the automatic search off.
- **C11 (new), frozen from 2.6 on:** repo address, `v<version>` tags, the three file names, the bytes of `update.txt`, the bridge rule of 3.1 for changing keys,
  and `--check`. A broken updater can't be repaired by an update.
- C12 (new): a version number is never published twice.
- C7 gets stricter: `PrepareBackups` also refuses a folder that anyone but administrators and SYSTEM can open.
- DEC-006 signed updates; DEC-007 app languages in text files. README (it says "doesn't go online"), SECURITY, security baseline, releases and gotchas follow.

## 6. Verification
1. Unit tests with a raw `TcpListener` on 127.0.0.1: newest, newer, older, `2.10` against `2.9`, 404, 500, HTML page, one changed character, signature of a foreign key, signature of the
   recovery key, the two-hop bridge (2.6 to 2.7 to newest, and a 2.7 copy while 2.7 is the newest), CRLF, too long, redirect, closed port, stalled, dripping and cut-off answers, wrong hash, cancel, two checks at once; trial that fails, hangs or can't start; replace while the exe runs,
   with a file locked for a moment and for long, read-only, with a second open copy, already replaced, newer on disk; clean-up with foreign files next to it.
2. Window tests (English set through the settings): first page, live switch in all ten languages, settings, every About state, offer, Later, cancel, errors, spam.
3. Text checks for all languages: same keys and placeholders, newest news, every letter in Onest, nothing clipped or overlapping; pictures of every page, looked at. Turkish capitals.
4. Real runs on this PC with Defender on: a test build updates itself from a local server, without admin rights by an agent, then **once as administrator by the operator** (trial folder, replace,
   "Open again", GitHub button), if possible also from a standard account and from an exe on a OneDrive desktop.
5. After publishing and before telling anyone: an unpublished lower-numbered build with the real keys updates from GitHub, with the operator's VPN on.
6. Independent review of this plan (9.5 or more), then of the finished code.
Not possible here: Windows 10, other antivirus programs. The release notes say so.

## 7. Changed after the code review (7.5, 2 blockers, all points fixed)
- Leftover trial folders are no longer cleaned up (3.5, step 7): other accounts can create folders with such names. A power cut during a trial leaves 0.5 MB behind.
- Places without hard links: rename the old exe, move the new one in, rename back after an error (3.5, steps 2 and 5).
- A backup folder that others can open is repaired instead of refused, so nobody loses Undo (section 5, C7).
- Limits that old copies keep forever are wider: 300 MB, one hour in total, 30 s without data. TLS 1.3 is tried if 1.2 fails.
- "Blocked" is remembered like "Later". A second open copy waits for the first one and notices that the update is done.
- `release.ps1` works without bridge files, removes its draft after an error, and waits until GitHub serves the new files.

## 8. Changed in 2.7
- 3.6 didn't work: `CreateProcessWithTokenW` failed on the operator's PC. `Desktop.Open` asks the Windows desktop (`ShellWindows`) to open things instead.
- After an update the app closes and opens again by itself; "Open again / Later" is gone.
