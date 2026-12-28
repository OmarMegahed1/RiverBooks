using MediatR;

namespace RiverBooks.Payments.Contracts;

public record OrderPaymentConfirmedIntegrationEvent(
  Guid PaymentId,
  Guid OrderId) : INotification;
