# DEC-007 — App languages in plain text files

**Status:** ACCEPTED
**Date:** 2026-12-08
**Decision by:** the operator (ten languages at once)

## Context
Players who need a language tool often don't read English well. Translators should be able to help without knowing code.

## Decision
One file per language, `src/text/<code>.txt`, with lines like `key = text`, built into the exe. English is complete and steps in for missing
texts. XAML uses `{DynamicResource t.key}`, code uses `Words.Get`, and switching works without a restart.

## Consequences
Every new text needs ten lines before a release: the tests fail if a key, a placeholder, the newest news or a letter in our font is missing, or if a text
doesn't fit on its page. Agents translate, a different agent proofreads, and players can correct a word on GitHub (`src/text/README.md`).
