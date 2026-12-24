using MyRestApi.Contracts;

namespace MyRestApi.Services;

public interface IUserService
{
    Task<UserResponse?> RegisterAsync(RegisterUserRequest request, CancellationToken cancellationToken);

    Task<LoginResult?> LoginAsync(LoginRequest request, CancellationToken cancellationToken);

    Task<bool> LogoutAsync(Guid userSessionId, Guid userId, CancellationToken cancellationToken);

    Task<PagedUsersResponse> SearchUsersAsync(string? search, int page, int pageSize, CancellationToken cancellationToken);

    Task<UserResponse?> GetUserByIdAsync(Guid userId, CancellationToken cancellationToken);
}

public record LoginResult(Guid UserId, string AccessToken, DateTimeOffset ExpiresAtUtc);
