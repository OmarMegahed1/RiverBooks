using RiverBooks.Payments.Contracts;

namespace RiverBooks.Payments.Endpoints;

public record CreatePaymentRequest(Guid OrderId, PaymentMethod Method, decimal Amount);
