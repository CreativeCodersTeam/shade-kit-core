"""CSV export of the order list."""
from csv_text import to_csv
from order_list import list_orders


def export_orders(orders, customer_id):
    """Return the orders of one customer as CSV text, oldest first."""
    rows = [[o["id"], o["date"], o["total"], o["note"]] for o in list_orders(orders, customer_id)]
    return to_csv(["id", "date", "total", "note"], rows)
