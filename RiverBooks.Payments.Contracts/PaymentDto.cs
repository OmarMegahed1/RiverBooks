namespace RiverBooks.Payments.Contracts;

public record PaymentDto(
  Guid PaymentId,
  Guid OrderId,
  decimal Amount,
  Currency Currency,
  PaymentMethod Method,
  PaymentStatus Status,
  DateTimeOffset DateCreated);
