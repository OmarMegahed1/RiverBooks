using MediatR;
using RiverBooks.Users.Contracts;

namespace RiverBooks.Payments.UseCases;

internal static class UserResolution
{
  public static async Task<UserDetails?> ResolveAsync(
    IMediator mediator,
    string emailAddress,
    CancellationToken cancellationToken)
  {
    var userResult = await mediator.Send(
      new UserDetailsByEmailQuery(emailAddress),
      cancellationToken);
    if (userResult.IsSuccess)
    {
      return userResult.Value;
    }

    return null;
  }
}
