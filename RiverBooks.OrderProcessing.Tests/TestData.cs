using RiverBooks.OrderProcessing.Domain;

namespace RiverBooks.OrderProcessing.Tests;

/// <summary>
/// Shared test data for Order tests (domain fixtures).
/// </summary>
internal static class OrderTestData
{
  internal static Address DefaultAddress => new("Street1", "Street2", "Cairo", "Cairo", "12345", "Egypt");

  internal static Order CreateOrder(Guid userId, params OrderItem[] items)
  {
    return Order.Factory.Create(userId, DefaultAddress, DefaultAddress, items);
  }

  internal static Order CreateOrder(params OrderItem[] items)
  {
    return CreateOrder(Guid.NewGuid(), items);
  }
}
