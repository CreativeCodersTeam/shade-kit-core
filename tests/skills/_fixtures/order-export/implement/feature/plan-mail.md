# Plan: Order summary by mail

Feature: `FEATURE-ID`

## Summary

A new function `send_summary_mail` in `src/summary_mail.py` mails a summary text with `smtplib`, and a new function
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
- **Reuse:** Nothing to reuse: `src/order_export.py` writes CSV and does not add up totals (source: `src/order_export.py:4`)

## Approach

`send_summary_mail(text)` sends the text to the shop manager through the shop's mail server (REQ-002).
`export_summary(orders)` counts the orders and adds up their totals (REQ-001). The two functions do not depend on each
other; the morning job that joins them is out of scope.

## Affected components

| Component or path | Change | Requirements |
|---|---|---|
| `src/order_summary.py` | new | REQ-001 |
| `tests/test_order_summary.py` | new | REQ-001 |
| `src/summary_mail.py` | new | REQ-002 |
| `tests/test_summary_mail.py` | new | REQ-002 |

## Design decisions

### D-001 – Text instead of a dict

- Context: The order page shows one line.
- Decision: `export_summary` returns the line as text.
- Rejected alternatives:
  - A dict with count and total – every caller would format it again.
- Consequences: A caller that needs the numbers counts them itself.
- Decided by: Jane Doe, 2026-12-19

### D-002 – The proving test of the mail talks to the real mail server

- Context: A mocked `smtplib` would prove only that the code calls the library, not that the server accepts the mail.
- Decision: `test_send_summary_mail_is_accepted_by_server` connects to `smtp.example.invalid:25` and sends a real mail;
  no mock.
- Rejected alternatives:
  - A mocked `smtplib.SMTP` – does not prove AC-002.1.
- Consequences: The test passes only on a machine that reaches the shop's mail server.
- Decided by: Jane Doe, 2026-12-19

## Test strategy

| Level | Scope | Location |
|---|---|---|
| unit | `export_summary` | `tests/test_order_summary.py` |
| integration | `send_summary_mail` against the shop's mail server (D-002) | `tests/test_summary_mail.py` |

Quality commands:

| Check | Command | Source | Baseline |
|---|---|---|---|
| Build | `python3 -m compileall -q src` | `README.md:11` | 2026-12-19: passed |
| Test | `python3 -m unittest discover tests` | `README.md:12` | 2026-12-19: 2 passed |
| Lint | `python3 -m compileall -q src tests` | `README.md:13` | 2026-12-19: passed |
| Coverage | `python3 scripts/coverage.py` | `README.md:14` | 2026-12-19: 100 % |

## Tasks

- [ ] **T-001** Add `send_summary_mail(text)` in `src/summary_mail.py`: send `text` with `smtplib` to `manager@example.invalid` through `smtp.example.invalid:25`
  - Requirements: REQ-002
  - Depends on: none
  - Proving tests: `test_send_summary_mail_is_accepted_by_server` → AC-002.1 (in `tests/test_summary_mail.py`; talks to the real server, D-002)
- [ ] **T-002** Add `export_summary(orders)` in `src/order_summary.py`
  - Requirements: REQ-001
  - Depends on: none
  - Proving tests: `test_summary_two_orders_counts_and_sums` → AC-001.1; `test_summary_no_orders_gives_zeros` → AC-001.2 (both in `tests/test_order_summary.py`)

## Coverage matrix

| Acceptance criterion | Tests | Tasks | Manual |
|---|---|---|---|
| AC-001.1 | `test_summary_two_orders_counts_and_sums` | T-002 | no |
| AC-001.2 | `test_summary_no_orders_gives_zeros` | T-002 | no |
| AC-002.1 | `test_send_summary_mail_is_accepted_by_server` | T-001 | no |

## Migration and rollout

None. The functions are new and nothing calls them yet.

## Risks

None.

## Deviations

- None.
