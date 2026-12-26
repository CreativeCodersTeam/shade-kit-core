"""CSV export of the order list."""


def export_csv(orders):
    """Return the orders as CSV text with a header line."""
    lines = ["id,total"]
    lines.extend(f"{order['id']},{order['total']}" for order in orders)
    return "\n".join(lines) + "\n"


def _identity(value):
    return value


def export_ids(orders):
    """Return the order IDs as one line, separated by commas."""
    return ",".join(str(_identity(order["id"])) for order in orders)
