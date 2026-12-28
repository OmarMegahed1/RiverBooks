using System.Security.Claims;
using Ardalis.Result;
using Ardalis.Result.AspNetCore;
using FastEndpoints;
using MediatR;
using RiverBooks.Payments.Contracts;

namespace RiverBooks.Payments.Endpoints;

internal class CreatePayment : Endpoint<CreatePaymentRequest, CreatePaymentResponse>
{
  private readonly IMediator _mediator;

  public CreatePayment(IMediator mediator)
  {
    _mediator = mediator;
  }

  public override void Configure()
  {
    Post("/payments");
    Claims("EmailAddress");
  }

  public override async Task HandleAsync(CreatePaymentRequest request,
    CancellationToken ct)
  {
    var emailAddress = User.FindFirstValue("EmailAddress")!;

    var command = new CreatePaymentCommand(
      emailAddress,
      request.OrderId,
      request.Method,
      request.Amount);

    var result = await _mediator.Send(command, ct);

    if (!result.IsSuccess)
    {
      await SendResultAsync(result.ToMinimalApiResult());
      return;
    }

    await SendAsync(new CreatePaymentResponse(result.Value), 201, ct);
  }
}
