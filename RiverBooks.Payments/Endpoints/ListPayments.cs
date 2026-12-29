using Ardalis.Result;
using Ardalis.Result.AspNetCore;
using FastEndpoints;
using MediatR;
using RiverBooks.Payments.Contracts;

namespace RiverBooks.Payments.Endpoints;

internal class ListPayments : EndpointWithoutRequest<ListPaymentsResponse>
{
  private readonly IMediator _mediator;

  public ListPayments(IMediator mediator)
  {
    _mediator = mediator;
  }

  public override void Configure()
  {
    Get("/payments");
    Claims("EmailAddress");
  }

  public override async Task HandleAsync(CancellationToken ct)
  {
    var emailAddress = EndpointUser.GetEmailAddress(User);

    var command = new ListPaymentsForUserCommand(emailAddress);

    var result = await _mediator.Send(command, ct);

    if (result.IsSuccess)
    {
      await SendAsync(new ListPaymentsResponse(result.Value));
    }
    else
    {
      await SendResultAsync(result.ToMinimalApiResult());
    }
  }
}
