# Order owns the order lifecycle; Payment owns the financial transaction lifecycle

Status: accepted

The Order owns its lifecycle (Pending → Confirmed). The Payment owns the financial transaction lifecycle (Pending → Paid/Failed, or Refunded). An order uses payment events to decide when it is allowed to move forward; payment status does not replace order status.

Considered Options:
- Derive order status from payment status — rejected: it conflates the order's lifecycle with the payment's financial state.
- Store payment status on the order — rejected: the order's status would no longer be owned by the Order.
