using Ardalis.Result;
using FluentAssertions;
using OrderProcessing.Contracts;
using RiverBooks.OrderProcessing.Domain;
using RiverBooks.OrderProcessing.Endpoints;
using RiverBooks.OrderProcessing.Tests;
using RiverBooks.OrderProcessing.Tests.Fakes;
using RiverBooks.Users.Contracts;

namespace RiverBooks.OrderProcessing.Tests.Endpoints;

public class ListOrdersForUserQueryHandlerTests
{
  [Fact]
  public async Task IncludesOrderStatusInSummariesAsync()
  {
    var userId = Guid.NewGuid();
    var pending = OrderTestData.CreateOrder(userId, new OrderItem(Guid.NewGuid(), 1, 10m, "Pending book"));
    var confirmed = OrderTestData.CreateOrder(userId, new OrderItem(Guid.NewGuid(), 2, 5m, "Confirmed book"));
    confirmed.Confirm();

    var repository = new FakeOrderRepository();
    await repository.AddAsync(pending);
    await repository.AddAsync(confirmed);
    var mediator = new FakeMediator(_ => Result.Success(new UserDetails(userId, "user@example.com")));
    var handler = new ListOrdersForUserQueryHandler(repository, mediator);

    var result = await handler.Handle(new ListOrdersForUserQuery("user@example.com"), CancellationToken.None);

    result.IsSuccess.Should().BeTrue();
    result.Value.Should().BeEquivalentTo(new[]
    {
      new { OrderId = pending.Id, UserId = userId, Total = 10m, Status = OrderStatus.Pending },
      new { OrderId = confirmed.Id, UserId = userId, Total = 10m, Status = OrderStatus.Confirmed }
    });
  }
}
