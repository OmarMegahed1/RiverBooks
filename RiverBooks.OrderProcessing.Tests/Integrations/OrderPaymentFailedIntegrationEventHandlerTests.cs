using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using OrderProcessing.Contracts;
using RiverBooks.OrderProcessing.Domain;
using RiverBooks.OrderProcessing.Integrations;
using RiverBooks.OrderProcessing.Tests;
using RiverBooks.OrderProcessing.Tests.Fakes;
using RiverBooks.Payments.Contracts;

namespace RiverBooks.OrderProcessing.Tests.Integrations;

public class OrderPaymentFailedIntegrationEventHandlerTests
{
  private static Order CreateOrder()
  {
    var items = new[]
    {
      new OrderItem(Guid.NewGuid(), 2, 12.50m, "Book A")
    };

    return OrderTestData.CreateOrder(items);
  }

  [Fact]
  public async Task LeavesPendingOrderPendingWhenPaymentFailsAsync()
  {
    var order = CreateOrder();
    var repository = new FakeOrderRepository();
    await repository.AddAsync(order);
    var handler = new OrderPaymentFailedIntegrationEventHandler();

    await handler.Handle(
      new OrderPaymentFailedIntegrationEvent(order.Id, order.Id),
      CancellationToken.None);

    order.Status.Should().Be(OrderStatus.Pending);
  }
}
