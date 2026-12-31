namespace RiverBooks.Payments.Contracts;

public record OrderPaymentFailedIntegrationEvent(
  Guid PaymentId,
  Guid OrderId) : OrderPaymentIntegrationEvent(PaymentId, OrderId);
