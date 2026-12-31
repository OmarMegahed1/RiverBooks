namespace RiverBooks.Payments.Domain;

/// <summary>
/// Raised by persistence when the store rejects a new Payment because the
/// Order already has one (a concurrent create won the unique OrderId seat).
/// </summary>
internal sealed class PaymentAlreadyExistsException : Exception
{
  internal PaymentAlreadyExistsException()
    : base("The order already has a payment.")
  {
  }
}
