# Contributing

Thanks for helping! You don't have to write code: ideas and test reports are just as useful.

- **Tried a game?** Open a "Game report" issue, also if it didn't work.
- **Have an idea?** Open an "Idea" issue or write on [Telegram](https://t.me/business_nonstop).
- **Found a wrong word in your language?** Every text is in [`src/text`](src/text). Fix it there or open an issue.
- **Found a bug?** Open a "Bug" issue. Please don't post the EA app's logs: they can contain your account details.

## Code

1. Run `powershell -ExecutionPolicy Bypass -File build.ps1 -Test`. It must end with "All tests passed".
2. Keep it C# 5, without packages: the compiler that ships with Windows has to build it.
3. Keep changes small, and say in the pull request what you tested.

## What we won't add

- anything that gets around a licence, ownership or anti-cheat check
- changes to files in a game's install folder, or cheats
- downloads of games or languages
- anything that looks like an official EA product

Working with an AI agent? Start it in this folder; it reads `AGENTS.md` or `CLAUDE.md` first.
