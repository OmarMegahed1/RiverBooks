using FastEndpoints;
using FastEndpoints.Security;
using Microsoft.AspNetCore.Identity;
using RiverBooks.Users.Domain;

namespace RiverBooks.Users.UserEndpoints;

internal class Login : Endpoint<UserLoginRequest>
{
  private readonly UserManager<ApplicationUser> _userManager;

  public Login(UserManager<ApplicationUser> userManager)
  {
    _userManager = userManager;
  }
  public override void Configure()
  {
    Post("/users/login");
    AllowAnonymous();
  }

  public override async Task HandleAsync(UserLoginRequest request,
    CancellationToken ct)
  {
    var user = await _userManager.FindByEmailAsync(request.Email!);
    if (user == null)
    {
      await SendUnauthorizedAsync();
      return;
    }
    var loginSuccessful = await _userManager.CheckPasswordAsync(user, 
                      request.Password);

    if (!loginSuccessful)
    {
      await SendUnauthorizedAsync();
      return;
    }

    var jwtSecret = Config["Auth:JwtSecret"]!;
    var staffEmails = Config.GetSection("Auth:StaffEmails")
      .GetChildren()
      .Select(c => c.Value)
      .Where(v => !string.IsNullOrWhiteSpace(v))
      .Cast<string>()
      .ToArray();
    var isStaff = staffEmails.Contains(user.Email!, StringComparer.OrdinalIgnoreCase);

    var token = JWTBearer.CreateToken(jwtSecret, p =>
    {
      p["EmailAddress"] = user.Email!;
      if (isStaff)
      {
        // FastEndpoints JWT auth expects the short "role" claim, not ClaimTypes.Role
        p["role"] = "Staff";
      }
    });

    await SendAsync(new LoginResponse(token, user.Email!, isStaff), cancellation: ct);
  }

}
