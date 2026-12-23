# Diagnosis: The export of an empty list writes a header line

Feature: `FEATURE-ID`

## Reproduction

### Environment

Python 3, any platform.

### Steps

1. Call `export_csv([])` from `src/order_export.py`.

## Observed and expected behaviour

Observed: `id,total` and a line break.

Expected: an empty text, without a header line (DQ-1).

## Root cause

{{root cause with file and line evidence}}

## Ruled-out causes

{{causes checked and ruled out}}

## Affected code

{{affected files, types or functions, callers, and tests}}

## Regression test

{{target path, command, failure message, and test code}}

## Fix options

{{fix options with a recommendation}}

## Decisions

- **DQ-1** Which behaviour is right for an empty list: only the header line (README.md:6) or nothing (request.md:1)? → Nothing at all; the README is out of date. (origin: own; Jane Doe, 2026-12-21)

### Open topics

None.

Last ID: DQ-1
