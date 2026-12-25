"""The order list. An order has the keys id, customer_id, date, total (cents), and note (text, '' when empty)."""


def list_orders(orders, customer_id):
    """Return the orders of one customer, oldest first."""
    own = [order for order in orders if order["customer_id"] == customer_id]
    return sorted(own, key=lambda order: order["date"])
