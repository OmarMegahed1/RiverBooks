using RiverBooks.Payments.Domain;

namespace RiverBooks.Payments.Interfaces;

internal interface IPaymentRepository
{
  Task<Payment?> GetByIdAsync(Guid paymentId);
  Task<Payment?> GetByOrderIdAsync(Guid orderId);
  Task<List<Payment>> ListByUserIdAsync(Guid userId);
  Task AddAsync(Payment payment);
  Task SaveChangesAsync();
}
