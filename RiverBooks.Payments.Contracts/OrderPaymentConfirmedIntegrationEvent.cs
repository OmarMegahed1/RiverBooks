namespace RiverBooks.Payments.Contracts;

public record OrderPaymentConfirmedIntegrationEvent(
  Guid PaymentId,
  Guid OrderId) : OrderPaymentIntegrationEvent(PaymentId, OrderId);
