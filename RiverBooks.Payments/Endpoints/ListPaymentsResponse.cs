using RiverBooks.Payments.Contracts;

namespace RiverBooks.Payments.Endpoints;

public record ListPaymentsResponse(List<PaymentDto> Payments);
