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

  /// <summary>
  /// The shared payment details passed to the payment provider for
  /// creation and for confirmation.
  /// </summary>
  internal CreatePaymentDetails ToCreatePaymentDetails()
  {
    return new CreatePaymentDetails(Id, OrderId, Amount, Currency, Method);
  }

  internal static Payment Create(Guid orderId,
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

  /// <summary>
  /// Moves a Pending Payment to Paid. The transition is only allowed from
  /// Pending; the Order moves to Confirmed through the
  /// <see cref="OrderPaymentConfirmedIntegrationEvent"/> published after
  /// the Payment is saved.
  /// </summary>
  public void Confirm()
  {
    if (Status != PaymentStatus.Pending)
    {
      throw new InvalidOperationException($"Cannot confirm a Payment with status {Status}.");
    }

    Status = PaymentStatus.Paid;
  }

  /// <summary>
  /// Moves a Pending Payment to Failed. Only Pending Payments can fail;
  /// Paid and Failed are final.
  /// </summary>
  public void Fail()
  {
    if (Status != PaymentStatus.Pending)
    {
      throw new InvalidOperationException($"Cannot fail a Payment with status {Status}.");
    }

    Status = PaymentStatus.Failed;
  }
}
