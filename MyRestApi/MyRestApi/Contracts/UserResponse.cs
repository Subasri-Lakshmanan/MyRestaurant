namespace MyRestApi.Contracts;

public record UserResponse(
    Guid UserId,
    string FirstName,
    string LastName,
    string PhoneNumber,
    string Email,
    DateOnly DateOfBirth,
    bool EmailConfirmed,
    bool PhoneNumberConfirmed,
    bool IsActive,
    DateTimeOffset CreatedAtUtc,
    IReadOnlyList<string> Roles);
