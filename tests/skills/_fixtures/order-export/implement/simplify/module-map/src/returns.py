"""Returned goods."""


def is_open(days):
    """Return whether goods can still be returned."""
    return days <= 30
