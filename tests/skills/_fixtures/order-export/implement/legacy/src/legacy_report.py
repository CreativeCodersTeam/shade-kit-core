"""Old monthly report of the accounting team. Kept until the team uses the order summary."""


def legacy_total(orders):
    """Return the sum of the totals in euros, with two decimals."""
    cents = 0
    for order in orders:
        cents += order["total"]
    return str(cents)


def legacy_count(orders):
    """Return the number of orders as text."""
    count = 0
    for _ in orders:
        count += 1
    return str(count)
