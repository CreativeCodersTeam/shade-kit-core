import unittest

import context  # noqa: F401
from order_list import list_orders


class OrderListTests(unittest.TestCase):
    def test_list_orders_two_customers_returns_own_orders_oldest_first(self):
        orders = [
            {"id": 2, "customer_id": 7, "date": "2026-11-02"},
            {"id": 3, "customer_id": 8, "date": "2026-11-01"},
            {"id": 1, "customer_id": 7, "date": "2026-10-30"},
        ]

        self.assertEqual([order["id"] for order in list_orders(orders, 7)], [1, 2])

    def test_list_orders_draft_without_date_comes_last(self):
        orders = [
            {"id": 4, "customer_id": 7, "date": None},
            {"id": 1, "customer_id": 7, "date": "2026-10-30"},
        ]

        self.assertEqual([order["id"] for order in list_orders(orders, 7)], [1, 4])


if __name__ == "__main__":
    unittest.main()
