using MediatR;

namespace RiverBooks.Payments.Contracts;

public record OrderPaymentFailedIntegrationEvent(
  Guid PaymentId,
  Guid OrderId) : INotification;
