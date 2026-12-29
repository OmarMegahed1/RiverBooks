# Payments is a separate module with its own Contracts project

Status: accepted

The payment business area lives in its own module (RiverBooks.Payments) with its own contracts project (RiverBooks.Payments.Contracts), following the one-module-per-business-area convention. Cross-module access happens through Contracts and MediatR.

Considered Options:
- Put payments in the OrderProcessing module — rejected: payments are a distinct business area.
