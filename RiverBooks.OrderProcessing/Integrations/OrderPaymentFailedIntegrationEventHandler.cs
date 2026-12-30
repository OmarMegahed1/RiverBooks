using MediatR;
using RiverBooks.Payments.Contracts;

namespace RiverBooks.OrderProcessing.Integrations;

/// <summary>
/// The Order stays Pending when its Payment fails: an Order is Confirmed
/// only via its domain logic when a payment event says the Payment is Paid.
/// </summary>
internal class OrderPaymentFailedIntegrationEventHandler :
  INotificationHandler<OrderPaymentFailedIntegrationEvent>
{
  public Task Handle(OrderPaymentFailedIntegrationEvent notification,
    CancellationToken cancellationToken)
    => Task.CompletedTask;
}
