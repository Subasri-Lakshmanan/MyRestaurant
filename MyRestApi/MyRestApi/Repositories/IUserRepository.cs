using MyRestApi.Models;

namespace MyRestApi.Repositories;

public interface IUserRepository
{
    Task<bool> EmailExistsAsync(string email, CancellationToken cancellationToken);

    Task<Role?> FindRoleByNormalizedNameAsync(string normalizedName, CancellationToken cancellationToken);

    Task AddUserAsync(User user, UserRole userRole, CancellationToken cancellationToken);

    Task<User?> FindUserByEmailAsync(string email, CancellationToken cancellationToken);

    Task UpdateUserAsync(User user, CancellationToken cancellationToken);

    Task AddSessionAsync(UserSession session, CancellationToken cancellationToken);

    Task<UserSession?> FindActiveSessionByTokenHashAsync(string tokenHash, DateTimeOffset nowUtc, CancellationToken cancellationToken);

    Task<bool> RevokeSessionAsync(Guid userSessionId, Guid userId, DateTimeOffset nowUtc, CancellationToken cancellationToken);

    Task<int> CountUsersAsync(string? search, CancellationToken cancellationToken);

    Task<IReadOnlyList<User>> SearchUsersAsync(string? search, int skip, int take, CancellationToken cancellationToken);

    Task<User?> FindUserByIdAsync(Guid userId, CancellationToken cancellationToken);
}
