using Microsoft.EntityFrameworkCore;
using MyRestApi.Dal;
using MyRestApi.Models;

namespace MyRestApi.Repositories;

public class UserRepository(MyRestAppDbContext dbContext) : IUserRepository
{
    public Task<bool> EmailExistsAsync(string email, CancellationToken cancellationToken) =>
        dbContext.Users.AnyAsync(user => user.Email == email, cancellationToken);

    public Task<Role?> FindRoleByNormalizedNameAsync(string normalizedName, CancellationToken cancellationToken) =>
        dbContext.Roles.SingleOrDefaultAsync(role => role.NormalizedRoleName == normalizedName, cancellationToken);
 
   public async Task AddUserAsync(User user, UserRole userRole, CancellationToken cancellationToken)
    {
        user.UserRoles.Add(userRole);
        dbContext.Users.Add(user);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public Task<User?> FindUserByEmailAsync(string email, CancellationToken cancellationToken) =>
        dbContext.Users
            .Include(user => user.UserRoles)
            .ThenInclude(userRole => userRole.Role)
            .SingleOrDefaultAsync(user => user.Email == email, cancellationToken);

    public async Task UpdateUserAsync(User user, CancellationToken cancellationToken)
    {
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task AddSessionAsync(UserSession session, CancellationToken cancellationToken)
    {
        dbContext.UserSessions.Add(session);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public Task<UserSession?> FindActiveSessionByTokenHashAsync(
        string tokenHash,
        DateTimeOffset nowUtc,
        CancellationToken cancellationToken) =>
        dbContext.UserSessions
            .Include(session => session.User)
            .ThenInclude(user => user.UserRoles)
            .ThenInclude(userRole => userRole.Role)
            .SingleOrDefaultAsync(
                session => session.TokenHash == tokenHash
                    && session.RevokedAtUtc == null
                    && session.ExpiresAtUtc > nowUtc
                    && session.User.IsActive,
                cancellationToken);

    public async Task<bool> RevokeSessionAsync(
        Guid userSessionId,
        Guid userId,
        DateTimeOffset nowUtc,
        CancellationToken cancellationToken)
    {
        var session = await dbContext.UserSessions.SingleOrDefaultAsync(
            candidate => candidate.UserSessionId == userSessionId
                && candidate.UserId == userId
                && candidate.RevokedAtUtc == null,
            cancellationToken);

        if (session is null)
        {
            return false;
        }

        session.RevokedAtUtc = nowUtc;
        await dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }

    public Task<int> CountUsersAsync(string? search, CancellationToken cancellationToken) =>
        BuildUserSearchQuery(search).CountAsync(cancellationToken);

    public async Task<IReadOnlyList<User>> SearchUsersAsync(
        string? search,
        int skip,
        int take,
        CancellationToken cancellationToken) =>
        await BuildUserSearchQuery(search)
            .AsNoTracking()
            .Include(user => user.UserRoles)
            .ThenInclude(userRole => userRole.Role)
            .OrderBy(user => user.LastName)
            .ThenBy(user => user.FirstName)
            .Skip(skip)
            .Take(take)
            .ToListAsync(cancellationToken);

    public Task<User?> FindUserByIdAsync(Guid userId, CancellationToken cancellationToken) =>
        dbContext.Users
            .AsNoTracking()
            .Include(user => user.UserRoles)
            .ThenInclude(userRole => userRole.Role)
            .SingleOrDefaultAsync(user => user.UserId == userId, cancellationToken);

    private IQueryable<User> BuildUserSearchQuery(string? search)
    {
        var query = dbContext.Users.AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(user => user.FirstName.Contains(term)
                || user.LastName.Contains(term)
                || user.Email.Contains(term)
                || user.PhoneNumber.Contains(term));
        }

        return query;
    }
}
