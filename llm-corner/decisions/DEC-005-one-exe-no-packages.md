# DEC-005 — One exe, C# 5 and WPF, no packages

**Status:** ACCEPTED
**Date:** 2026-12-07
**Decision by:** the operator

## Context
Players should download one small file that just runs on Windows 10 and 11, and anyone should be able to build it.

## Decision
WPF on the .NET Framework that Windows already has, compiled by the `csc` that ships with it.

## Consequences
About 0.5 MB, no installer, no toolchain. The price is old C# 5 syntax and XAML loaded at runtime (`../docs/conventions/code.md`).
