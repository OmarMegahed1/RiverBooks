using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using OrderProcessing.Contracts;
using RiverBooks.OrderProcessing.Domain;
using RiverBooks.OrderProcessing.Integrations;
using RiverBooks.OrderProcessing.Tests;
using RiverBooks.OrderProcessing.Tests.Fakes;
using RiverBooks.Payments.Contracts;

namespace RiverBooks.OrderProcessing.Tests.Integrations;

public class OrderPaymentConfirmedIntegrationEventHandlerTests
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
  public async Task ConfirmsPendingOrderWhenPaymentIsConfirmedAsync()
  {
    var order = CreateOrder();
    var repository = new FakeOrderRepository();
    await repository.AddAsync(order);
    var handler = new OrderPaymentConfirmedIntegrationEventHandler(
      repository,
      NullLogger<OrderPaymentConfirmedIntegrationEventHandler>.Instance);

    await handler.Handle(
      new OrderPaymentConfirmedIntegrationEvent(order.Id, order.Id),
      CancellationToken.None);

    order.Status.Should().Be(OrderStatus.Confirmed);
  }

  [Fact]
  public async Task DoesNothingWhenOrderIsAlreadyConfirmedAsync()
  {
    var order = CreateOrder();
    order.Confirm();
    var repository = new FakeOrderRepository();
    await repository.AddAsync(order);
    var handler = new OrderPaymentConfirmedIntegrationEventHandler(
      repository,
      NullLogger<OrderPaymentConfirmedIntegrationEventHandler>.Instance);

    var act = () => handler.Handle(
      new OrderPaymentConfirmedIntegrationEvent(order.Id, order.Id),
      CancellationToken.None);

    await act.Should().NotThrowAsync();
    order.Status.Should().Be(OrderStatus.Confirmed);
  }

  [Fact]
  public async Task DoesNothingWhenOrderIsMissingAsync()
  {
    var repository = new FakeOrderRepository();
    var handler = new OrderPaymentConfirmedIntegrationEventHandler(
      repository,
      NullLogger<OrderPaymentConfirmedIntegrationEventHandler>.Instance);

    var act = () => handler.Handle(
      new OrderPaymentConfirmedIntegrationEvent(Guid.NewGuid(), Guid.NewGuid()),
      CancellationToken.None);

    await act.Should().NotThrowAsync();
  }

  [Fact]
  public async Task OrderStatusReflectsConfirmationAsync()
  {
    var order = CreateOrder();
    var repository = new FakeOrderRepository();
    await repository.AddAsync(order);
    var handler = new OrderPaymentConfirmedIntegrationEventHandler(
      repository,
      NullLogger<OrderPaymentConfirmedIntegrationEventHandler>.Instance);

    await handler.Handle(
      new OrderPaymentConfirmedIntegrationEvent(order.Id, order.Id),
      CancellationToken.None);

    var queryHandler = new GetOrderByIdQueryHandler(repository);
    var result = await queryHandler.Handle(
      new GetOrderByIdQuery(order.Id),
      CancellationToken.None);

    result.IsSuccess.Should().BeTrue();
    result.Value.Status.Should().Be(OrderStatus.Confirmed);
  }
}
