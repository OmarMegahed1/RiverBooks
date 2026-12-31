using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace RiverBooks.Payments.Tests.Fakes;

internal sealed class TestAuthHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
  public const string SchemeName = "test";

  public TestAuthHandler(IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger, UrlEncoder encoder)
    : base(options, logger, encoder)
  {
  }

  protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    => Task.FromResult(AuthenticateResult.NoResult());

  protected override Task HandleForbiddenAsync(AuthenticationProperties? authenticationProperties)
  {
    Context.Response.StatusCode = StatusCodes.Status403Forbidden;
    return Task.CompletedTask;
  }
}
