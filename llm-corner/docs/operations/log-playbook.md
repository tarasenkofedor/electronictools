# A Game Starts in the Wrong Language: First Moves

1. **What does the app say?** The status next to each language, and which one is marked Current.
2. **EA app log:** `%LOCALAPPDATA%\Electronic Arts\EA Desktop\Logs\EADesktopVerbose.log` and `EABackgroundServiceVerbose.log`. Search:

   | Text | Means |
   |---|---|
   | `using registry fallback [xx_XX]` | the install record has no language, so the registry value is used: the tool worked |
   | `locale[xx_XX]` near a game launch | the language the EA app really passed on |

3. **The game says "not entitled":** the copy doesn't include that language. Nothing to fix; undo (DEC-003).
4. **The EA app says Download instead of Play:** files are missing for that language. Undo.
5. **It still starts in the old language:** was the EA app exited or only closed? Switch to another language and back once.

Ask reporters for: Windows version, game, language from and to, the app's version, and the message. Never for logs in public:
they contain account details.
