# Paymob is the payment provider

Status: accepted

Paymob is used as the payment provider for Egypt. The Payments module talks to it through a provider abstraction (an interface plus a Paymob HTTP-client implementation and a stub for tests); Paymob webhooks and callbacks are handled separately.

Considered Options:
- Kashier, Fawry, Geidea — rejected: Paymob covers cards and Egyptian mobile wallets on a single account.

Known limitations:
- Paymob's Transaction Inquiry does not expose a decline signal. A transaction whose outcome cannot be determined (still pending, or neither pending nor successful) is reported as Pending, not Declined: Declined is final (it moves the Payment to Failed) and would prevent a later successful confirmation (e.g. a retry) of the same Payment. Consequently the Paymob provider never reports Declined, so Paymob payments can never become Failed through it.
- A transaction counts as confirmed only when it succeeded, was captured (is_capture), and has not been voided or refunded (is_void/is_voided/is_refund/is_refunded); Paymob can report success=true for a transaction that was later voided or refunded.
