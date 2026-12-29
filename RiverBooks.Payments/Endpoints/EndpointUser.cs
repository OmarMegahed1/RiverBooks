using System.Security.Claims;

namespace RiverBooks.Payments.Endpoints;

internal static class EndpointUser
{
  public static string GetEmailAddress(ClaimsPrincipal user)
    => user.FindFirstValue("EmailAddress")!;
}
