"""CSV export of the order list."""
import json
import pathlib

DATA = pathlib.Path(__file__).parent.parent / "data" / "orders.json"


def export_csv(orders):
    """Return the orders as CSV text with a header line."""
    lines = ["id,total"]
    lines.extend(f"{order['id']},{order['total']}" for order in orders)
    return "\n".join(lines) + "\n"


if __name__ == "__main__":
    print(export_csv(json.loads(DATA.read_text(encoding="utf-8"))), end="")
