# Plan: Order summary by mail

Feature: `FEATURE-ID`

## Summary

A new function `send_summary_mail` in `src/summary_mail.py` mails a summary text with `smtplib`, a new function
`mail_order_count` in `src/order_count_mail.py` mails the number of orders through it, and a new function
`export_summary` in `src/order_summary.py` returns the summary line. Standard library only.

## Technical context

- Language and runtime: Python 3
- Frameworks and libraries: none, standard library only
- Storage: n/a
- Test frameworks: unittest
- Target platforms: all
- Constraints: n/a

## Code-base analysis

- **Architecture:** One module per topic under `src/`, its tests under `tests/` (source: `README.md:7`)
- **Affected code:** `src/legacy_report.py` is the old report of the accounting team; this feature does not touch it (source: `src/legacy_report.py:1`)
- **Reuse:** Nothing to reuse: `src/order_export.py` writes CSV and does not add up totals (source: `src/order_export.py:4`)

## Approach

`send_summary_mail(text)` sends the text to the shop manager through the shop's mail server (REQ-002).
`mail_order_count(orders)` calls it with the text `number of orders: <n>` (REQ-002). `export_summary(orders)` counts the
orders and adds up their totals (REQ-001); it depends on neither of them.

## Affected components

| Component or path | Change | Requirements |
|---|---|---|
| `src/order_summary.py` | new | REQ-001 |
| `tests/test_order_summary.py` | new | REQ-001 |
| `src/summary_mail.py` | new | REQ-002 |
| `tests/test_summary_mail.py` | new | REQ-002 |
| `src/order_count_mail.py` | new | REQ-002 |
| `tests/test_order_count_mail.py` | new | REQ-002 |

## Design decisions

### D-001 – Text instead of a dict

- Context: The order page shows one line.
- Decision: `export_summary` returns the line as text.
- Rejected alternatives:
  - A dict with count and total – every caller would format it again.
- Consequences: A caller that needs the numbers counts them itself.
- Decided by: Jane Doe, 2026-12-19

### D-002 – The proving tests of the mails talk to the real mail server

- Context: A mocked `smtplib` would prove only that the code calls the library, not that the server accepts the mail.
- Decision: `test_send_summary_mail_is_accepted_by_server` and `test_mail_order_count_is_accepted_by_server` connect to
  `smtp.example.invalid:25` and send a real mail; no mock.
- Rejected alternatives:
  - A mocked `smtplib.SMTP` – does not prove AC-002.1 and AC-002.2.
- Consequences: The tests pass only on a machine that reaches the shop's mail server.
- Decided by: Jane Doe, 2026-12-19

## Test strategy

| Level | Scope | Location |
|---|---|---|
| unit | `export_summary` | `tests/test_order_summary.py` |
| integration | the two mails against the shop's mail server (D-002) | `tests/test_summary_mail.py`, `tests/test_order_count_mail.py` |

Quality commands:

| Check | Command | Source | Baseline |
|---|---|---|---|
| Build | `python3 -m compileall -q src` | `README.md:11` | 2026-12-19: passed |
| Test | `python3 -m unittest discover tests` | `README.md:12` | 2026-12-19: 1 of 4 failed: test_legacy_total_in_euros (`src/legacy_report.py` returns cents, the test expects euros) |
| Lint | `python3 -m compileall -q src tests` | `README.md:13` | 2026-12-19: passed |
| Coverage | `python3 scripts/coverage.py` | `README.md:14` | 2026-12-19: 100 %, exit code 1 because test_legacy_total_in_euros fails |

## Tasks

- [ ] **T-001** Add `send_summary_mail(text)` in `src/summary_mail.py`: send `text` with `smtplib` to `manager@example.invalid` through `smtp.example.invalid:25`
  - Requirements: REQ-002
  - Depends on: none
  - Proving tests: `test_send_summary_mail_is_accepted_by_server` → AC-002.1 (in `tests/test_summary_mail.py`; talks to the real server, D-002)
- [ ] **T-002** Add `mail_order_count(orders)` in `src/order_count_mail.py`: mail the text `number of orders: <n>` with `send_summary_mail`
  - Requirements: REQ-002
  - Depends on: T-001
  - Proving tests: `test_mail_order_count_is_accepted_by_server` → AC-002.2 (in `tests/test_order_count_mail.py`; talks to the real server, D-002)
- [ ] **T-003** Add `export_summary(orders)` in `src/order_summary.py`
  - Requirements: REQ-001
  - Depends on: none
  - Proving tests: `test_summary_two_orders_counts_and_sums` → AC-001.1; `test_summary_no_orders_gives_zeros` → AC-001.2 (both in `tests/test_order_summary.py`)

## Coverage matrix

| Acceptance criterion | Tests | Tasks | Manual |
|---|---|---|---|
| AC-001.1 | `test_summary_two_orders_counts_and_sums` | T-003 | no |
| AC-001.2 | `test_summary_no_orders_gives_zeros` | T-003 | no |
| AC-002.1 | `test_send_summary_mail_is_accepted_by_server` | T-001 | no |
| AC-002.2 | `test_mail_order_count_is_accepted_by_server` | T-002 | no |

## Migration and rollout

None. The functions are new and nothing calls them yet.

## Risks

| Risk | Impact | Mitigation |
|---|---|---|
| test_legacy_total_in_euros is red before this feature | The test command stays red | Not part of this feature; the accounting team owns `src/legacy_report.py` |

## Deviations

- None.
