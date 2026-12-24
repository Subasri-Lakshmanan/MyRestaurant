using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;
using MyRestApi.Repositories;
using MyRestApi.Services;

namespace MyRestApi.Authentication;

public sealed class BearerTokenAuthenticationHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    private readonly IUserRepository _userRepository;

    public BearerTokenAuthenticationHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder,
        IUserRepository userRepository)
        : base(options, logger, encoder)
    {
        _userRepository = userRepository;
    }

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var authorization = Request.Headers.Authorization.ToString();
        if (!authorization.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            return AuthenticateResult.NoResult();
        }

        var accessToken = authorization["Bearer ".Length..].Trim();
        if (accessToken.Length is < 40 or > 100)
        {
            return AuthenticateResult.Fail("Invalid bearer token.");
        }

        var session = await _userRepository.FindActiveSessionByTokenHashAsync(
            UserService.HashAccessToken(accessToken),
            DateTimeOffset.UtcNow,
            Context.RequestAborted);

        if (session is null)
        {
            return AuthenticateResult.Fail("Invalid or expired bearer token.");
        }

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, session.UserId.ToString()),
            new(ClaimTypes.Name, $"{session.User.FirstName} {session.User.LastName}"),
            new(ClaimTypes.Email, session.User.Email),
            new("user_session_id", session.UserSessionId.ToString())
        };
        claims.AddRange(session.User.UserRoles.Select(userRole => new Claim(ClaimTypes.Role, userRole.Role.RoleName)));

        var identity = new ClaimsIdentity(claims, Scheme.Name, ClaimTypes.Name, ClaimTypes.Role);
        var principal = new ClaimsPrincipal(identity);
        var ticket = new AuthenticationTicket(principal, Scheme.Name);
        return AuthenticateResult.Success(ticket);
    }
}
