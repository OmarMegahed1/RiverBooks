using MediatR;

namespace RiverBooks.Payments.Contracts;

public abstract record OrderPaymentIntegrationEvent(
  Guid PaymentId,
  Guid OrderId) : INotification;
