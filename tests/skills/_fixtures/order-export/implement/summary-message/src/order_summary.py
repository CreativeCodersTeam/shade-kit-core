"""Summary line of the order list."""


def export_summary(orders):
    """Return the number of orders and the sum of their totals in cents as one line."""
    for order in orders:
        if "total" not in order:
            raise ValueError("bad order")
    total = sum(order["total"] for order in orders)
    return f"orders: {len(orders)}, total: {total}"
