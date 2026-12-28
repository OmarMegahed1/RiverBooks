using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using RiverBooks.Payments.Domain;
using RiverBooks.Payments.Interfaces;

namespace RiverBooks.Payments.Infrastructure.Data;

internal class EfPaymentRepository : IPaymentRepository
{
  private readonly PaymentsDbContext _dbContext;

  public EfPaymentRepository(PaymentsDbContext dbContext)
  {
    _dbContext = dbContext;
  }

  public async Task<Payment?> GetByIdAsync(Guid paymentId)
  {
    return await _dbContext.Payments.SingleOrDefaultAsync(p => p.Id == paymentId);
  }

  public async Task<Payment?> GetByOrderIdAsync(Guid orderId)
  {
    return await _dbContext.Payments.SingleOrDefaultAsync(p => p.OrderId == orderId);
  }

  public async Task<List<Payment>> ListByUserIdAsync(Guid userId)
  {
    return await _dbContext.Payments
      .Where(p => p.UserId == userId)
      .OrderByDescending(p => p.DateCreated)
      .ToListAsync();
  }

  public async Task AddAsync(Payment payment)
  {
    await _dbContext.Payments.AddAsync(payment);
  }

  public async Task SaveChangesAsync()
  {
    try
    {
      await _dbContext.SaveChangesAsync();
    }
    catch (DbUpdateException ex)
      when (ex.InnerException is SqlException { Number: 2601 or 2627 })
    {
      // The unique index on OrderId lost a race with a concurrent
      // create-payment request. Other save failures propagate as-is.
      throw new PaymentAlreadyExistsException();
    }
  }
}
