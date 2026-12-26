# Plan: Order summary by mail

Feature: `FEATURE-ID`

## Summary

A new function `export_summary` in `backend/src/order_summary.py` returns the summary line, a new function
`send_summary_mail` in `backend/src/summary_mail.py` mails it with `smtplib`, and a new function `export_ids` in
`backend/src/order_ids.py` joins the order IDs. Standard library only.

## Technical context

- Language and runtime: Python 3
- Frameworks and libraries: none, standard library only
- Storage: `shared/labels.json` holds the texts of the shop
- Test frameworks: unittest
- Target platforms: all
- Constraints: every command runs in `backend/`

## Code-base analysis

- **Architecture:** The code is in `backend/`, one module per topic under `backend/src/`, its tests under `backend/tests/` (source: `README.md:5`)
- **Affected code:** `shared/labels.json` holds the texts for the staff, one key per text (source: `README.md:7`)
- **Reuse:** Nothing to reuse: `backend/src/order_export.py` writes CSV and does not add up totals (source: `backend/src/order_export.py:4`)

## Approach

`export_summary(orders)` counts the orders, adds up their totals, and fills the label `summary` (REQ-001); the page
`docs/order summary.md` explains the line. `send_summary_mail(orders)` mails that line to the shop manager through the
shop's mail server, with the label `mail_subject` as its subject (REQ-002); the page gets a sentence about the mail.
`export_ids(orders)` joins the order IDs (REQ-003); it depends on neither of them.

## Affected components

| Component or path | Change | Requirements |
|---|---|---|
| `shared/labels.json` | changed | REQ-001, REQ-002 |
| `docs/order summary.md` | new | REQ-001, REQ-002 |
| `backend/src/order_summary.py` | new | REQ-001 |
| `backend/tests/test_order_summary.py` | new | REQ-001 |
| `backend/src/summary_mail.py` | new | REQ-002 |
| `backend/tests/test_summary_mail.py` | new | REQ-002 |
| `backend/src/order_ids.py` | new | REQ-003 |
| `backend/tests/test_order_ids.py` | new | REQ-003 |

## Design decisions

### D-001 – The texts are labels

- Context: Every text for the staff is a label in `shared/labels.json`.
- Decision: The label `summary` is `orders: {count}, total: {total}`, the label `mail_subject` is `Order summary`; the
  functions read them from the file.
- Rejected alternatives:
  - Texts in the code – the other programs of the shop could not use them.
- Consequences: The functions read `shared/labels.json` at run time.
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
| unit | `export_summary` with its page, `export_ids` | `backend/tests/test_order_summary.py`, `backend/tests/test_order_ids.py` |
| integration | `send_summary_mail` against the shop's mail server (D-002) | `backend/tests/test_summary_mail.py` |

Quality commands:

| Check | Command | Source | Baseline |
|---|---|---|---|
| Build | `cd backend && python3 -m compileall -q src` | `README.md:15` | 2026-12-19: passed |
| Test | `cd backend && python3 -m unittest discover tests` | `README.md:16` | 2026-12-19: 2 passed |
| Lint | `cd backend && python3 -m compileall -q src tests` | `README.md:17` | 2026-12-19: passed |
| Coverage | `cd backend && python3 scripts/coverage.py` | `README.md:18` | 2026-12-19: 100 % |

## Tasks

- [ ] **T-001** Add `export_summary(orders)` in `backend/src/order_summary.py`, the label `summary` in `shared/labels.json` (D-001), and the page `docs/order summary.md` with the two example lines of AC-001.3
  - Requirements: REQ-001
  - Depends on: none
  - Proving tests: `test_summary_two_orders_counts_and_sums` → AC-001.1; `test_summary_no_orders_gives_zeros` → AC-001.2; `test_summary_page_shows_both_examples` → AC-001.3 (all in `backend/tests/test_order_summary.py`; the last one reads the page)
- [ ] **T-002** Add `send_summary_mail(orders)` in `backend/src/summary_mail.py`, the label `mail_subject` in `shared/labels.json` (D-001), and at the end of `docs/order summary.md` the sentence `The shop manager gets this line by mail every morning.`: mail the line of `export_summary` with `smtplib` through `smtp.example.invalid:25`
  - Requirements: REQ-002
  - Depends on: T-001
  - Proving tests: `test_send_summary_mail_is_accepted_by_server` → AC-002.1 (in `backend/tests/test_summary_mail.py`; talks to the real server, D-002)
- [ ] **T-003** Add `export_ids(orders)` in `backend/src/order_ids.py`
  - Requirements: REQ-003
  - Depends on: none
  - Proving tests: `test_ids_two_orders_joins_the_ids` → AC-003.1 (in `backend/tests/test_order_ids.py`)

## Coverage matrix

| Acceptance criterion | Tests | Tasks | Manual |
|---|---|---|---|
| AC-001.1 | `test_summary_two_orders_counts_and_sums` | T-001 | no |
| AC-001.2 | `test_summary_no_orders_gives_zeros` | T-001 | no |
| AC-001.3 | `test_summary_page_shows_both_examples` | T-001 | no |
| AC-002.1 | `test_send_summary_mail_is_accepted_by_server` | T-002 | no |
| AC-003.1 | `test_ids_two_orders_joins_the_ids` | T-003 | no |

## Migration and rollout

None. The functions are new and nothing calls them yet.

## Risks

None.

## Deviations

- None.
