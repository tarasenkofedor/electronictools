# DEC-002 — Delete the install record instead of editing it

**Status:** ACCEPTED
**Date:** 2026-12-07
**Decision by:** the operator

## Context
The EA app takes a game's language from its encrypted install record, not from the registry.

## Decision
Set the registry value, then delete the record. The EA app rebuilds it and reads the language from the registry.

## Consequences
No decryption and no format to keep up with. All games are read again on the next start, which was harmless in every test. Undo
works the same way and never restores the old record (contract C4). Rejected: decrypting and editing the record (fragile, and
tampering with the EA app's own data).
