using RiverBooks.OrderProcessing.Domain;

namespace RiverBooks.OrderProcessing.Interfaces;

internal interface IOrderRepository
{
  Task<Order?> GetByIdAsync(Guid orderId);
  Task<List<Order>> ListByUserIdAsync(Guid userId);
  Task AddAsync(Order order);
  Task SaveChangesAsync();
}
