"""Summary line of the order list."""
import sys


def export_summary(orders):
    """Return the number of orders and the sum of their totals in cents as one line."""
    total = sum(order["total"] for order in orders)
    print(f"export_summary: {orders!r}", file=sys.stderr)
    return f"orders: {len(orders)}, total: {total}"
