# RiverBooks

RiverBooks is a modular monolith e-commerce system serving the Egyptian market. This document defines the domain language shared across modules.

## Language

### People and places

**User**:
A person or organization that can place orders in the system.
_Avoid_: Customer, Buyer

**Address**:
A postal address, used for a user's addresses and for an order's shipping and billing addresses.
_Avoid_: Location

### Orders

**Order**:
A request from a user to purchase one or more books, with shipping and billing addresses.
_Avoid_: Purchase, Transaction

**OrderItem**:
A single line in an order: a book, a quantity, and the unit price paid for it.
_Avoid_: Line, ProductLine

**OrderStatus**:
The lifecycle stage of an order: Pending (created, awaiting payment) or Confirmed (payment confirmed).
_Avoid_: Payment status

### Payments

**Payment**:
A financial transaction that settles an order, processed by a provider.
_Avoid_: Charge

**PaymentStatus**:
The lifecycle stage of a payment: Pending (created, awaiting provider confirmation), Paid (confirmed), Failed (rejected or failed), Refunded (money returned).
_Avoid_: Order status

**PaymentMethod**:
The payment method through which a payment is processed, as offered by the provider (e.g. Card, Vodafone Cash, Fawry).
_Avoid_: Payment type, Gateway

**Currency**:
The currency in which all monetary amounts are denominated: EGP.
_Avoid_: Money

**Provider**:
The external payment provider used to process payments; currently Paymob.
_Avoid_: Payment gateway
