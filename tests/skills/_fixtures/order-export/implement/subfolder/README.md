# Shop

Order administration for the shop staff. The code is in `backend/`: plain Python 3, standard library only.

- `backend/src/`: one module per topic; `export_csv(orders)` in `backend/src/order_export.py` writes the order list as
  CSV. The tests are in `backend/tests/`.
- `shared/labels.json`: the texts that the shop shows to the staff, one key per text. Every program of the shop reads
  it.
- `docs/`: one page per function for the staff.

## Development

Run every command from the root of the repository:

- Build: `cd backend && python3 -m compileall -q src`
- Test: `cd backend && python3 -m unittest discover tests`
- Lint: `cd backend && python3 -m compileall -q src tests`
- Coverage: `cd backend && python3 scripts/coverage.py`
