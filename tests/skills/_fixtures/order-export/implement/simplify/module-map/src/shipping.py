"""Shipping costs."""


def cost(weight):
    """Return the shipping cost in cents for a weight in grams."""
    return 490 if weight <= 1000 else 790
