# Orders are created before payment; each order has a single payment equal to the order total

Status: accepted

An order is created first (status Pending) and payments are attached later. In v1 an order has exactly one payment, and its amount must equal the order total (the sum of its order items).

Considered Options:
- Multiple or partial payments allowed — rejected for v1: it would require tracking a remaining amount and overpayment rules.
- Payment first, order derived from the payment — rejected: orders must exist before they can be purchased.
