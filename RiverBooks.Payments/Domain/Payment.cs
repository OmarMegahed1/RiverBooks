using Ardalis.GuardClauses;
using RiverBooks.Payments.Contracts;

namespace RiverBooks.Payments.Domain;

internal class Payment
{
  public Guid Id { get; private set; }
  public Guid OrderId { get; private set; }
  public Guid UserId { get; private set; }
  public decimal Amount { get; private set; }
  public Currency Currency { get; private set; } = Currency.EGP;
  public PaymentMethod Method { get; private set; }
  public PaymentStatus Status { get; private set; } = PaymentStatus.Pending;
  public DateTimeOffset DateCreated { get; private set; }

  private Payment()
  {
    // EF materialization
  }

  internal PaymentDto ToDto()
  {
    return new PaymentDto(Id,
      OrderId,
      Amount,
      Currency,
      Method,
      Status,
      DateCreated);
  }

  internal class Factory
  {
    public static Payment Create(Guid orderId,
      Guid userId,
      decimal amount,
      PaymentMethod method)
    {
      Guard.Against.Default(orderId);
      Guard.Against.Default(userId);
      Guard.Against.Negative(amount);

      return new Payment
      {
        Id = Guid.NewGuid(),
        OrderId = orderId,
        UserId = userId,
        Amount = amount,
        Method = method
      };
    }
  }
}
