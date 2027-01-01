namespace RiverBooks.Payments.Contracts;

/// <summary>
/// The details of a Payment to create at the external payment provider.
/// </summary>
public record CreatePaymentDetails(
  Guid PaymentId,
  Guid OrderId,
  decimal Amount,
  Currency Currency,
  PaymentMethod Method);
