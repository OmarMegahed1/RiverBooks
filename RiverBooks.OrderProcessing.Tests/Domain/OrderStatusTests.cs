using FluentAssertions;
using OrderProcessing.Contracts;
using RiverBooks.OrderProcessing.Tests;

namespace RiverBooks.OrderProcessing.Tests.Domain;

public class OrderStatusTests
{
  [Fact]
  public void NewOrderHasPendingStatus()
  {
    var order = OrderTestData.CreateOrder();

    order.Status.Should().Be(OrderStatus.Pending);
  }

  [Fact]
  public void ConfirmTransitionsPendingOrderToConfirmed()
  {
    var order = OrderTestData.CreateOrder();

    order.Confirm();

    order.Status.Should().Be(OrderStatus.Confirmed);
  }

  [Fact]
  public void ConfirmRejectsInvalidTransitionFromConfirmed()
  {
    var order = OrderTestData.CreateOrder();
    order.Confirm();

    var act = () => order.Confirm();

    act.Should().Throw<InvalidOperationException>();
    order.Status.Should().Be(OrderStatus.Confirmed);
  }
}
