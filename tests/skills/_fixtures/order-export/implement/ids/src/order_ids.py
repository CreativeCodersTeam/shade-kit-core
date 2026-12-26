"""IDs of the order list."""


def export_ids(orders):
    """Return the order IDs as one line, separated by commas."""
    return ",".join(str(order["id"]) for order in orders)
