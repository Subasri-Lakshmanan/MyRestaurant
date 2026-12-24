namespace MyRestApi.Contracts;

public record LoginResponse(string Message, Guid UserId, string AccessToken, string TokenType, DateTimeOffset ExpiresAtUtc);
