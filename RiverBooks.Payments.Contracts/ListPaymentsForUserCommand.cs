using Ardalis.Result;
using MediatR;

namespace RiverBooks.Payments.Contracts;

public record ListPaymentsForUserCommand(string EmailAddress) :
  IRequest<Result<List<PaymentDto>>>;
