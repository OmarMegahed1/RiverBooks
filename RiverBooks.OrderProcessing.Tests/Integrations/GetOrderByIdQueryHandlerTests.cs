using Ardalis.Result;
using FluentAssertions;
using OrderProcessing.Contracts;
using RiverBooks.OrderProcessing.Domain;
using RiverBooks.OrderProcessing.Integrations;
using RiverBooks.OrderProcessing.Tests;
using RiverBooks.OrderProcessing.Tests.Fakes;

namespace RiverBooks.OrderProcessing.Tests.Integrations;

public class GetOrderByIdQueryHandlerTests
{
  private static Order CreateOrder()
  {
    var items = new[]
    {
      new OrderItem(Guid.NewGuid(), 2, 12.50m, "Book A"),
      new OrderItem(Guid.NewGuid(), 3, 7.25m, "Book B")
    };

    return OrderTestData.CreateOrder(items);
  }

  [Fact]
  public async Task ReturnsOrderDetailsWhenOrderExistsAsync()
  {
    var order = CreateOrder();
    var repository = new FakeOrderRepository();
    await repository.AddAsync(order);
    var handler = new GetOrderByIdQueryHandler(repository);

    var result = await handler.Handle(new GetOrderByIdQuery(order.Id), CancellationToken.None);

    result.IsSuccess.Should().BeTrue();
    result.Value.OrderId.Should().Be(order.Id);
    result.Value.UserId.Should().Be(order.UserId);
    result.Value.Total.Should().Be(46.75m);
    result.Value.Status.Should().Be(OrderStatus.Pending);
  }

  [Fact]
  public async Task ReturnsConfirmedStatusAfterOrderIsConfirmedAsync()
  {
    var order = CreateOrder();
    order.Confirm();
    var repository = new FakeOrderRepository();
    await repository.AddAsync(order);
    var handler = new GetOrderByIdQueryHandler(repository);

    var result = await handler.Handle(new GetOrderByIdQuery(order.Id), CancellationToken.None);

    result.IsSuccess.Should().BeTrue();
    result.Value.Status.Should().Be(OrderStatus.Confirmed);
  }

  [Fact]
  public async Task ReturnsNotFoundWhenOrderDoesNotExistAsync()
  {
    var handler = new GetOrderByIdQueryHandler(new FakeOrderRepository());

    var result = await handler.Handle(new GetOrderByIdQuery(Guid.NewGuid()), CancellationToken.None);

    result.Status.Should().Be(ResultStatus.NotFound);
  }
}
