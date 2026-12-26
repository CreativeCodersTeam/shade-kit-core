"""Price arithmetic in cents."""


def with_tax(cents, percent):
    """Return the price with tax, rounded to a cent."""
    return round(cents * (100 + percent) / 100)
