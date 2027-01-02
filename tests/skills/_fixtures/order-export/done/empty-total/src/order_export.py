"""CSV export of the order list."""


def export_csv(orders):
    """Return the orders as CSV text with a header line."""
    lines = ["id,total"]
    lines.extend(f"{order['id']},{order.get('total', '')}" for order in orders)
    return "\n".join(lines) + "\n"
