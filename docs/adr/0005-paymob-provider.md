# Paymob is the payment provider

Status: accepted

Paymob is used as the payment provider for Egypt. The Payments module talks to it through a provider abstraction (an interface plus a Paymob HTTP-client implementation and a stub for tests); Paymob webhooks and callbacks are handled separately.

Considered Options:
- Kashier, Fawry, Geidea — rejected: Paymob covers cards and Egyptian mobile wallets on a single account.
