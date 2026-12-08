# DEC-001 — llm-corner documentation system

**Status:** ACCEPTED
**Date:** 2026-12-08
**Decision by:** the operator

## Context
The project started as a one-evening fix for one game and grew fast. What was learned lived in a chat and in one agent's private
memory, so a new agent would have started from zero.

## Decision
One directory, `llm-corner/`, holds every fact an agent needs, sorted by content and lifecycle. Root `CLAUDE.md` and `AGENTS.md`
are short entry shims. Set up from the operator's llm-corner-kickoff template, without the parts for servers, databases,
several repos and parallel sessions.

## Consequences
New agents get full context in minutes. The session-close checklist (`../protocols/lifecycle.md`) is not optional.
