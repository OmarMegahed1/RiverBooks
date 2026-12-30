using MediatR;
using Microsoft.Extensions.Logging;
using OrderProcessing.Contracts;
using RiverBooks.OrderProcessing.Interfaces;
using RiverBooks.Payments.Contracts;

namespace RiverBooks.OrderProcessing.Integrations;

internal class OrderPaymentConfirmedIntegrationEventHandler :
  INotificationHandler<OrderPaymentConfirmedIntegrationEvent>
{
  private readonly IOrderRepository _orderRepository;
  private readonly ILogger<OrderPaymentConfirmedIntegrationEventHandler> _logger;

  public OrderPaymentConfirmedIntegrationEventHandler(
    IOrderRepository orderRepository,
    ILogger<OrderPaymentConfirmedIntegrationEventHandler> logger)
  {
    _orderRepository = orderRepository;
    _logger = logger;
  }

  public async Task Handle(OrderPaymentConfirmedIntegrationEvent notification,
    CancellationToken cancellationToken)
  {
    var order = await _orderRepository.GetByIdAsync(notification.OrderId);
    if (order is null)
    {
      _logger.LogError(
        "Order {OrderId} not found while handling OrderPaymentConfirmedIntegrationEvent for PaymentId {PaymentId}",
        notification.OrderId,
        notification.PaymentId);
      return;
    }

    if (order.Status != OrderStatus.Pending)
    {
      // Already Confirmed: nothing to do.
      _logger.LogInformation(
        "Order {OrderId} is already {Status} while handling OrderPaymentConfirmedIntegrationEvent for PaymentId {PaymentId}",
        notification.OrderId,
        order.Status,
        notification.PaymentId);
      return;
    }

    // The Order owns its lifecycle: only its domain logic can confirm it.
    order.Confirm();
    await _orderRepository.SaveChangesAsync();
  }
}
