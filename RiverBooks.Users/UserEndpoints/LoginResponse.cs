namespace RiverBooks.Users.UserEndpoints;

public record LoginResponse(string AccessToken, string Email, bool IsStaff);
