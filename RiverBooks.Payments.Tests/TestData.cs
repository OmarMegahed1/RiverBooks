using Ardalis.Result;
using MediatR;
using OrderProcessing.Contracts;
using RiverBooks.Payments.Tests.Fakes;
using RiverBooks.Users.Contracts;

namespace RiverBooks.Payments.Tests;

/// <summary>
/// Shared test data and helpers for Payments tests.
/// </summary>
internal static class TestData
{
  internal const string UserEmail = "user@example.com";
  internal static readonly Guid DefaultUserId = Guid.Parse("11111111-1111-1111-1111-111111111111");
  internal static readonly UserDetails DefaultUser = new UserDetails(DefaultUserId, UserEmail);

  /// <summary>
  /// Builds a <see cref="FakeMediator" /> that answers the two cross-module
  /// requests the handlers make: a User lookup by email and an Order lookup by id.
  /// A <c>null</c> user or order means "not found".
  /// </summary>
  internal static FakeMediator BuildMediator(UserDetails? user, GetOrderByIdResponse? order)
  {
    object Respond(object request) => request switch
    {
      UserDetailsByEmailQuery q when user is not null && user.EmailAddress == q.EmailAddress
        => Result.Success<UserDetails>(user),
      UserDetailsByEmailQuery => Result<UserDetails>.Forbidden(),
      GetOrderByIdQuery q when order is not null && order.OrderId == q.OrderId
        => Result.Success<GetOrderByIdResponse>(order),
      _ => Result<GetOrderByIdResponse>.NotFound()
    };

    return new FakeMediator(Respond);
  }
}
