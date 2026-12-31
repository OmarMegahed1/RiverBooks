using RiverBooks.OrderProcessing.Domain;
using RiverBooks.OrderProcessing.Interfaces;

namespace RiverBooks.OrderProcessing.Tests.Fakes;

internal sealed class FakeOrderRepository : IOrderRepository
{
  private readonly List<Order> _orders = new();

  public Task<Order?> GetByIdAsync(Guid orderId)
  {
    return Task.FromResult(_orders.SingleOrDefault(o => o.Id == orderId));
  }

  public Task<List<Order>> ListByUserIdAsync(Guid userId)
  {
    return Task.FromResult(_orders.Where(o => o.UserId == userId).ToList());
  }

  public Task AddAsync(Order order)
  {
    _orders.Add(order);
    return Task.CompletedTask;
  }

  public Task SaveChangesAsync() => Task.CompletedTask;
}
