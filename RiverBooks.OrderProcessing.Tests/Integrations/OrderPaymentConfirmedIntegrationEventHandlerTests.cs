using Ardalis.Result;
using FluentAssertions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using OrderProcessing.Contracts;
using RiverBooks.OrderProcessing.Domain;
using RiverBooks.OrderProcessing.Endpoints;
using RiverBooks.OrderProcessing.Integrations;
using RiverBooks.OrderProcessing.Tests;
using RiverBooks.OrderProcessing.Tests.Fakes;
using RiverBooks.Payments.Contracts;
using RiverBooks.Users.Contracts;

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

  [Fact]
  public async Task OrderIsListedWithConfirmedStatusWhenPaymentIsConfirmedAsync()
  {
    var userId = Guid.NewGuid();
    var order = OrderTestData.CreateOrder(userId, new OrderItem(Guid.NewGuid(), 2, 12.50m, "Book A"));
    var repository = new FakeOrderRepository();
    await repository.AddAsync(order);
    var handler = new OrderPaymentConfirmedIntegrationEventHandler(
      repository,
      NullLogger<OrderPaymentConfirmedIntegrationEventHandler>.Instance);

    await handler.Handle(
      new OrderPaymentConfirmedIntegrationEvent(order.Id, order.Id),
      CancellationToken.None);

    // GET /orders lists orders for the user via ListOrdersForUserQuery.
    var mediator = new FakeMediator(_ => Result.Success(new UserDetails(userId, "user@example.com")));
    var listHandler = new ListOrdersForUserQueryHandler(repository, mediator);
    var result = await listHandler.Handle(
      new ListOrdersForUserQuery("user@example.com"),
      CancellationToken.None);

    result.IsSuccess.Should().BeTrue();
    result.Value.Should().ContainSingle();
    result.Value[0].Status.Should().Be(OrderStatus.Confirmed);
  }

  [Fact]
  public async Task LogsErrorWhenOrderIsMissingAsync()
  {
    var repository = new FakeOrderRepository();
    var logger = new CapturingLogger();
    var handler = new OrderPaymentConfirmedIntegrationEventHandler(
      repository,
      logger);

    await handler.Handle(
      new OrderPaymentConfirmedIntegrationEvent(Guid.NewGuid(), Guid.NewGuid()),
      CancellationToken.None);

    logger.LogLevels.Should().Contain(LogLevel.Error);
  }

  private sealed class CapturingLogger : ILogger<OrderPaymentConfirmedIntegrationEventHandler>
  {
    public List<LogLevel> LogLevels { get; } = new();

    public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

    public bool IsEnabled(LogLevel logLevel) => true;

    public void Log<TState>(
      LogLevel logLevel,
      EventId eventId,
      TState state,
      Exception? exception,
      Func<TState, Exception?, string> formatter)
    {
      LogLevels.Add(logLevel);
    }
  }
}
