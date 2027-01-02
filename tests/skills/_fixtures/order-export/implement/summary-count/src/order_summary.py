"""Summary line of the order list."""


def export_summary(orders):
    """Return the number of orders and the sum of their totals in cents as one line."""
    totals = [order["total"] for order in orders]
    return f"orders: {len(set(totals))}, total: {sum(totals)}"
