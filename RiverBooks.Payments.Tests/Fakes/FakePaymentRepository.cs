using RiverBooks.Payments.Domain;
using RiverBooks.Payments.Interfaces;

namespace RiverBooks.Payments.Tests.Fakes;

internal sealed class FakePaymentRepository : IPaymentRepository
{
  private readonly List<Payment> _payments = new();

  /// <summary>
  /// When true, the next <see cref="SaveChangesAsync"/> throws
  /// <see cref="PaymentAlreadyExistsException"/>, simulating the unique-index
  /// breach that happens when a concurrent request wins the "last seat" for
  /// an Order.
  /// </summary>
  public bool ThrowOnNextSaveChanges { get; set; }

  /// <summary>
  /// When set, the next <see cref="SaveChangesAsync"/> throws this exception
  /// instead, simulating an unrelated persistence failure.
  /// </summary>
  public Exception? ThrowOnNextSaveChangesException { get; set; }

  public Task<Payment?> GetByIdAsync(Guid paymentId)
    => Task.FromResult(_payments.SingleOrDefault(p => p.Id == paymentId));

  public Task<Payment?> GetByOrderIdAsync(Guid orderId)
    => Task.FromResult(_payments.SingleOrDefault(p => p.OrderId == orderId));

  public Task<List<Payment>> ListByUserIdAsync(Guid userId)
    => Task.FromResult(_payments
      .Where(p => p.UserId == userId)
      .OrderByDescending(p => p.DateCreated)
      .ToList());

  public Task AddAsync(Payment payment)
  {
    _payments.Add(payment);
    return Task.CompletedTask;
  }

  public Task SaveChangesAsync()
  {
    if (ThrowOnNextSaveChanges)
    {
      ThrowOnNextSaveChanges = false;
      throw new PaymentAlreadyExistsException();
    }

    if (ThrowOnNextSaveChangesException is not null)
    {
      var exception = ThrowOnNextSaveChangesException;
      ThrowOnNextSaveChangesException = null;
      throw exception;
    }

    return Task.CompletedTask;
  }
}
