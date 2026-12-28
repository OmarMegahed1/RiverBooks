using System.Security.Claims;
using Ardalis.Result;
using Ardalis.Result.AspNetCore;
using FastEndpoints;
using MediatR;
using RiverBooks.Payments.Contracts;

namespace RiverBooks.Payments.Endpoints;

internal class GetPaymentById : Endpoint<GetPaymentByIdRequest, PaymentDto>
{
  private readonly IMediator _mediator;

  public GetPaymentById(IMediator mediator)
  {
    _mediator = mediator;
  }

  public override void Configure()
  {
    Get("/payments/{Id}");
    Claims("EmailAddress");
  }

  public override async Task HandleAsync(GetPaymentByIdRequest request,
    CancellationToken ct)
  {
    var emailAddress = User.FindFirstValue("EmailAddress")!;

    var command = new GetPaymentByIdCommand(emailAddress,
      request.Id);

    var result = await _mediator.Send(command, ct);

    if (!result.IsSuccess)
    {
      await SendResultAsync(result.ToMinimalApiResult());
      return;
    }

    await SendAsync(result.Value);
  }
}
