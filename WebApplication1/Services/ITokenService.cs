using WebApplication1.Models;

namespace WebApplication1.Services;

public interface ITokenService
{
    (string Token, DateTimeOffset ExpiresAt) CreateAccessToken(
        ApplicationUser user,
        IEnumerable<string> roles);

    string CreateRefreshToken();
    string HashRefreshToken(string token);
}
