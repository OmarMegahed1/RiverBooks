using Ardalis.Result;
using MediatR;

namespace RiverBooks.Payments.Contracts;

public record ConfirmPaymentCommand(string EmailAddress,
  Guid PaymentId) :
  IRequest<Result<PaymentDto>>;
