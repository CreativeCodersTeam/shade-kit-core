"""CSV export of the order list."""


def export_csv(orders):
    """Return the orders as CSV text with a header line."""
    lines = ["id,total"]
    lines.extend(f"{order['id']},{order['total']}" for order in orders)
    return "\n".join(lines) + "\n"


def export_csv_semicolon(orders):
    """Return the orders as CSV text with a semicolon as separator, for German spreadsheet programs."""
    lines = []
    lines.append("id;total")
    for order in orders:
        order_id = order["id"]
        order_total = order["total"]
        line = str(order_id) + ";" + str(order_total)
        lines.append(line)
    text = ""
    for line in lines:
        text = text + line + "\n"
    return text
