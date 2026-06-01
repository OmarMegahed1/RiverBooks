using Ardalis.Result;
using MediatR;
using RiverBooks.Users.Contracts;
using RiverBooks.Users.Interfaces;

namespace RiverBooks.Users.Integrations;

internal class UserDetailsByEmailHandler :
  IRequestHandler<UserDetailsByEmailQuery, Result<UserDetails>>
{
  private readonly IApplicationUserRepository _userRepository;

  public UserDetailsByEmailHandler(IApplicationUserRepository userRepository)
  {
    _userRepository = userRepository;
  }

  public async Task<Result<UserDetails>> Handle(UserDetailsByEmailQuery request,
    CancellationToken cancellationToken)
  {
    var user = await _userRepository.GetUserByEmailAsync(request.EmailAddress);

    if (user is null)
    {
      return Result.Unauthorized();
    }

    return new UserDetails(Guid.Parse(user.Id), user.Email!);
  }
}
