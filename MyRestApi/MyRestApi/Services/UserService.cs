using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MyRestApi.Contracts;
using MyRestApi.Models;
using MyRestApi.Repositories;

namespace MyRestApi.Services;

public class UserService(IUserRepository userRepository, IPasswordHasher<User> passwordHasher) : IUserService
{
    private static readonly TimeSpan SessionLifetime = TimeSpan.FromMinutes(15);
    private static readonly PasswordHasher<User> DummyPasswordHasher = new();
    private static readonly User DummyUser = new();
    private static readonly string DummyPasswordHash = DummyPasswordHasher.HashPassword(DummyUser, "not-a-real-user-password");

    public async Task<UserResponse?> RegisterAsync(RegisterUserRequest request, CancellationToken cancellationToken)
    {
        if (request.DateOfBirth == default || request.DateOfBirth >= DateOnly.FromDateTime(DateTime.UtcNow))
        {
            throw new ArgumentException("Date of birth must be a valid date in the past.", nameof(request));
        }

        var email = NormalizeEmail(request.Email);
        if (await userRepository.EmailExistsAsync(email, cancellationToken))
        {
            return null;
        }

        var customerRole = await userRepository.FindRoleByNormalizedNameAsync("CUSTOMER", cancellationToken)
            ?? throw new InvalidOperationException("The default Customer role has not been seeded. Apply the database migrations.");

        var user = new User
        {
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            PhoneNumber = request.PhoneNumber.Trim(),
            Email = email,
            DateOfBirth = request.DateOfBirth,
            CreatedAtUtc = DateTimeOffset.UtcNow
        };
        user.PasswordHash = passwordHasher.HashPassword(user, request.Password);

        var userRole = new UserRole
        {
            UserId = user.UserId,
            RoleId = customerRole.RoleId,
            Role = customerRole,
            AssignedAtUtc = DateTimeOffset.UtcNow
        };

        try
        {
            await userRepository.AddUserAsync(user, userRole, cancellationToken);
        }
        catch (DbUpdateException)
        {
            if (await userRepository.EmailExistsAsync(email, cancellationToken))
            {
                return null;
            }

            throw;
        }

        return ToResponse(user);
    }

    public async Task<LoginResult?> LoginAsync(LoginRequest request, CancellationToken cancellationToken)
    {
        var email = NormalizeEmail(request.Email);
        var user = await userRepository.FindUserByEmailAsync(email, cancellationToken);
        var passwordVerification = user is null
            ? passwordHasher.VerifyHashedPassword(DummyUser, DummyPasswordHash, request.Password)
            : passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.Password);

        if (user is null)
        {
            return null;
        }

        var now = DateTimeOffset.UtcNow;
        if (user.LockoutEndUtc > now || !user.IsActive)
        {
            return null;
        }

        if (passwordVerification == PasswordVerificationResult.Failed)
        {
            user.AccessFailedCount++;
            if (user.AccessFailedCount >= 5)
            {
                user.LockoutEndUtc = now.AddMinutes(15);
                user.AccessFailedCount = 0;
            }

            user.UpdatedAtUtc = now;
            await userRepository.UpdateUserAsync(user, cancellationToken);
            return null;
        }

        user.AccessFailedCount = 0;
        user.LockoutEndUtc = null;
        user.UpdatedAtUtc = now;
        if (passwordVerification == PasswordVerificationResult.SuccessRehashNeeded)
        {
            user.PasswordHash = passwordHasher.HashPassword(user, request.Password);
        }

        await userRepository.UpdateUserAsync(user, cancellationToken);

        var accessToken = GenerateAccessToken();
        var expiresAt = now.Add(SessionLifetime);
        var session = new UserSession
        {
            UserId = user.UserId,
            TokenHash = HashAccessToken(accessToken),
            CreatedAtUtc = now,
            ExpiresAtUtc = expiresAt
        };
        await userRepository.AddSessionAsync(session, cancellationToken);

        return new LoginResult(user.UserId, accessToken, expiresAt);
    }

    public Task<bool> LogoutAsync(Guid userSessionId, Guid userId, CancellationToken cancellationToken) =>
        userRepository.RevokeSessionAsync(userSessionId, userId, DateTimeOffset.UtcNow, cancellationToken);

    public async Task<PagedUsersResponse> SearchUsersAsync(
        string? search,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        var totalCount = await userRepository.CountUsersAsync(search, cancellationToken);
        var users = await userRepository.SearchUsersAsync(search, (page - 1) * pageSize, pageSize, cancellationToken);
        return new PagedUsersResponse(users.Select(ToResponse).ToArray(), page, pageSize, totalCount);
    }

    public async Task<UserResponse?> GetUserByIdAsync(Guid userId, CancellationToken cancellationToken)
    {
        var user = await userRepository.FindUserByIdAsync(userId, cancellationToken);
        return user is null ? null : ToResponse(user);
    }

    public static string HashAccessToken(string accessToken) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(accessToken)));

    private static string GenerateAccessToken() =>
        Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');

    private static string NormalizeEmail(string email) => email.Trim().ToUpperInvariant();

    private static UserResponse ToResponse(User user) => new(
        user.UserId,
        user.FirstName,
        user.LastName,
        user.PhoneNumber,
        user.Email,
        user.DateOfBirth,
        user.EmailConfirmed,
        user.PhoneNumberConfirmed,
        user.IsActive,
        user.CreatedAtUtc,
        user.UserRoles.Select(userRole => userRole.Role.RoleName).Order().ToArray());
}
