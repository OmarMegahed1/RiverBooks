# Spec: Egypt payments feature (Paymob)

## Issue Breakdown

This spec is the umbrella for the feature. Implementation is split into three dependency-ordered issues (all labelled `ready-for-agent`):

1. #2 — Order readiness for payments (OrderStatus + GetOrderByIdQuery)
2. #3 — Payments module with stub provider
3. #4 — Paymob provider and payment integration events

## Problem Statement

RiverBooks is an e-commerce system for Egypt built as a modular monolith (.NET 8, FastEndpoints, MediatR, EF Core + SQL Server). Orders can be created at checkout (status Pending) but the system has no payment capability: there is no Payment domain model, use case, endpoint, persistence, or provider integration. Customers cannot complete purchases using Egyptian payment methods (cards, Egyptian mobile wallets, kiosk cash).

## Solution

Add a new Payments module (projects `RiverBooks.Payments` and `RiverBooks.Payments.Contracts`, plus a test project) that:

- models a Payment (a financial transaction tied to exactly one Order; in v1 its amount must equal the Order's total),
- processes payments through a provider abstraction (`IPaymentProvider`) with a Paymob HTTP-client implementation and a stub for tests,
- publishes integration events so the Order (which owns its lifecycle) can move to Confirmed when its Payment becomes Paid,
- exposes authenticated endpoints for creating, listing, and getting payments, enforcing that only the Order's owner can act on an Order.

Concomitantly:

- The Order gains an `OrderStatus` (`Pending`, `Confirmed`).
- OrderProcessing gains a get-order-by-id query so the Payments module can load an Order and validate ownership and amount.
- A new connection string (`PaymentsConnectionString`) and a Payments database/schema are added.

## User Stories

1. As a customer, I want to pay for my order using a card or an Egyptian mobile wallet, so that my purchase can be completed.
2. As a customer, I want to see the payments linked to my orders, so that I can review them.
3. As a customer, I want to see the details and status of a specific payment, so that I know its state.
4. As a customer, I want my Order's status to update to Confirmed automatically once its Payment is confirmed, so that I can see the Order as fulfilled.
5. As a customer, I want to receive a clear error when I try to pay for an Order that does not exist.
6. As a customer, I want to receive a clear error when I try to pay for an Order owned by another User.
7. As a customer, I want to receive a clear error when the Payment amount does not match the Order total.
8. As a customer, I want to receive a clear error when the Order already has a Payment.
9. As a system, I want Payment status transitions (Pending → Paid/Failed, or Refunded) to follow the Payment aggregate's rules.
10. As a system, I want payment events (Payment confirmed/failed) to be published as integration events, so that other modules can react (e.g., the Order moves to Confirmed).
11. As a developer, I want the Payments module registered in the composition root with its own DbContext and connection string.
12. As a customer, I want to create a Payment only for an Order that is Pending (Orders already Confirmed cannot receive a new Payment).

## Implementation Decisions

- New projects: `RiverBooks.Payments`, `RiverBooks.Payments.Contracts`, `RiverBooks.Payments.Tests`.
- Modified projects: `RiverBooks.Web` (Program.cs module registration; appsettings.json new `PaymentsConnectionString`), `RiverBooks.OrderProcessing` (Order gains `OrderStatus`; add a get-order-by-id query + handler), `RiverBooks.sln`.
- Domain terms (per CONTEXT.md): Order, OrderItem, OrderStatus (Pending, Confirmed), Payment, PaymentStatus (Pending, Paid, Failed, Refunded), PaymentMethod (Card, Vodafone Cash, Fawry), Currency (EGP), Provider (Paymob).
- Order rules: the Order total is the sum of its OrderItems (`UnitPrice × Quantity`). In v1 an Order has exactly one Payment, and the Payment's amount must equal the Order total.
- Order rule: an Order is Confirmed iff its single Payment is Paid.
- Payment rules: a Payment is created in Pending; it becomes Paid when the provider confirms it, Failed when the provider rejects it, Refunded when refunded.
- Provider abstraction: `IPaymentProvider` (create/confirm/refund operations) with a Paymob HTTP-client implementation in the Payments module Infrastructure and a stub for tests. Paymob webhooks/callbacks are out of scope for v1.
- Cross-module access (per ADR 0004): no project references between modules; shared types live in Contracts projects; cross-module messages flow via MediatR. The Order is loaded by the Payments module via a new query in OrderProcessing.Contracts (`GetOrderByIdQuery`) with its handler in the OrderProcessing module; `IOrderRepository` gains a get-by-id method.
- API: endpoints in the Payments module (FastEndpoints), requiring the JWT claim `EmailAddress`; ownership is enforced (the Order's UserId must match the authenticated User).
- Schema: new Payments schema/database; the Order gains a Status column (`OrderStatus`) with an EF migration in the OrderProcessing project.
- Integration events: `RiverBooks.Payments.Contracts` defines `OrderPaymentConfirmedIntegrationEvent` (and `OrderPaymentFailedIntegrationEvent`); OrderProcessing handles them to move the Order to Confirmed (or keep it Pending).
- Follows ADRs: 0001 (order owns its lifecycle; payment owns the financial transaction lifecycle), 0002 (orders are created before payment; single payment equal to the order total), 0003 (Payments is a separate module with its own Contracts project), 0004 (cross-module via Contracts + MediatR), 0005 (Paymob is the provider).

## Testing Decisions

- Good tests exercise external behavior, not implementation details: use cases with in-memory fakes for the repository and provider seams; endpoint tests through the existing FastEndpoints.Testing host pattern (as in RiverBooks.Books.Tests); architecture tests (ArchUnitNET) for the new modules.
- Prior art: RiverBooks.Books.Tests (TestFixture<Program>, xUnit, FluentAssertions), RiverBooks.OrderProcessing.Tests (ArchUnitNET architecture tests), Result/Guard/FluentValidation patterns for use case validation.
- Proposed seams (confirm with the user):
  1. Use-case seam (new): in-memory fakes implementing `IOrderRepository` (get order by id) and `IPaymentProvider`.
  2. Endpoint seam (existing): FastEndpoints.Testing `TestFixture<Program>` pattern.
  3. Integration event seam (existing pattern): MediatR notification handlers with test doubles.

## Out of Scope

- Paymob webhook/callback handling (v1).
- Frontend changes (`riverbooks-web`).
- Multiple or partial payments, refunds via API, instalments, kiosk cash flows.
- Order statuses beyond Pending/Confirmed.

## Further Notes

- Payment confirmation in v1 is simulated via the stub provider in tests; real provider callbacks are out of scope.
- The get-order-by-id query must be added to OrderProcessing (new query in OrderProcessing.Contracts + handler in the OrderProcessing module, backed by a new `IOrderRepository.GetByIdAsync`).
- Adding `OrderStatus` to the Order requires an EF migration in the OrderProcessing project.
