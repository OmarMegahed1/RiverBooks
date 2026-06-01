using MediatR;
using Microsoft.Extensions.Logging;
using RiverBooks.EmailSending.Contracts;
using RiverBooks.Users.Contracts;

namespace RiverBooks.OrderProcessing.Domain;

internal class SendConfirmationEmailOrderCreatedEventHandler :
  INotificationHandler<OrderCreatedEvent>
{
  private readonly IMediator _mediator;
  private readonly ILogger<SendConfirmationEmailOrderCreatedEventHandler> _logger;

  public SendConfirmationEmailOrderCreatedEventHandler(
    IMediator mediator,
    ILogger<SendConfirmationEmailOrderCreatedEventHandler> logger)
  {
    _mediator = mediator;
    _logger = logger;
  }

  public async Task Handle(OrderCreatedEvent notification, 
    CancellationToken ct)
  {
    var userByIdQuery = new UserDetailsByIdQuery(notification.Order.UserId);

    var result = await _mediator.Send(userByIdQuery);

    if(!result.IsSuccess)
    {
      _logger.LogWarning(
        "Order confirmation email skipped: user lookup failed for OrderId {OrderId} UserId {UserId} Status {Status} Errors {Errors}",
        notification.Order.Id,
        notification.Order.UserId,
        result.Status,
        string.Join("; ", result.Errors));
      return;
    }
    string userEmail = result.Value.EmailAddress;

    var command = new SendEmailCommand()
    {
      To = userEmail,
      From = "noreply@test.com",
      Subject = "Your RiverBooks Purchase",
      Body = $"You bought {notification.Order.OrderItems.Count} items."
    };
    Guid emailId = await _mediator.Send(command);

    // TODO: Do something with emailId

  }
}

