using Ardalis.Result;
using FluentAssertions;
using OrderProcessing.Contracts;
using RiverBooks.OrderProcessing.Domain;
using RiverBooks.OrderProcessing.Endpoints;
using RiverBooks.OrderProcessing.Integrations;
using RiverBooks.OrderProcessing.Tests;
using RiverBooks.OrderProcessing.Tests.Fakes;
using RiverBooks.Payments.Contracts;
using RiverBooks.Users.Contracts;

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

  [Fact]
  public async Task OrderIsListedAsPendingWhenPaymentFailsAsync()
  {
    var userId = Guid.NewGuid();
    var order = OrderTestData.CreateOrder(userId, new OrderItem(Guid.NewGuid(), 2, 12.50m, "Book A"));
    var repository = new FakeOrderRepository();
    await repository.AddAsync(order);
    var handler = new OrderPaymentFailedIntegrationEventHandler();

    await handler.Handle(
      new OrderPaymentFailedIntegrationEvent(order.Id, order.Id),
      CancellationToken.None);

    // GET /orders lists orders for the user via ListOrdersForUserQuery.
    var mediator = new FakeMediator(_ => Result.Success(new UserDetails(userId, "user@example.com")));
    var listHandler = new ListOrdersForUserQueryHandler(repository, mediator);
    var result = await listHandler.Handle(
      new ListOrdersForUserQuery("user@example.com"),
      CancellationToken.None);

    result.IsSuccess.Should().BeTrue();
    result.Value.Should().ContainSingle();
    result.Value[0].Status.Should().Be(OrderStatus.Pending);
  }
}
