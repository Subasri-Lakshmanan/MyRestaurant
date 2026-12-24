using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MyRestApi.Contracts;
using MyRestApi.Services;

namespace MyRestApi.Controllers;

[ApiController]
[Route("api/users")]
public class 
    UserController(IUserService userService, ILogger<UserController> logger) : ControllerBase
{
    [HttpPost("register")]
    [ProducesResponseType<RegistrationResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Register(RegisterUserRequest request, CancellationToken cancellationToken)
    {
        var user = await userService.RegisterAsync(request, cancellationToken);
        if (user is null)
        {
            return Conflict(new { message = "An account with this email already exists." });
        }

        logger.LogInformation("Registered user {UserId}.", user.UserId);
        return CreatedAtAction(
            nameof(GetById),
            new { id = user.UserId },
            new RegistrationResponse("Registration successful.", user));
    }

    [HttpPost("login")]
    [AllowAnonymous]
    [ProducesResponseType<LoginResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Login(LoginRequest request, CancellationToken cancellationToken)
    {
        var login = await userService.LoginAsync(request, cancellationToken);
        if (login is null)
        {
            logger.LogWarning("Login attempt was rejected.");
            return Unauthorized(new { message = "Invalid email or password, or the account is unavailable." });
        }

        logger.LogInformation("User login succeeded.");
        return Ok(new LoginResponse(
            "Login successful.",
            login.UserId,
            login.AccessToken,
            "Bearer",
            login.ExpiresAtUtc));
    }

    [HttpPost("logout")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Logout(CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId)
            || !Guid.TryParse(User.FindFirstValue("user_session_id"), out var userSessionId))
        {
            return Unauthorized(new { message = "The authenticated session is invalid." });
        }

        await userService.LogoutAsync(userSessionId, userId, cancellationToken);
        logger.LogInformation("User {UserId} logged out.", userId);
        return NoContent();
    }

    [HttpGet]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType<PagedUsersResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<PagedUsersResponse>> Search(
        [FromQuery] string? search,
        [FromQuery, System.ComponentModel.DataAnnotations.RangeAttribute(1, 1_000_000)] int page = 1,
        [FromQuery, System.ComponentModel.DataAnnotations.RangeAttribute(1, 100)] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        if (search?.Length > 100)
        {
            return BadRequest(new { message = "Search text cannot exceed 100 characters." });
        }

        var users = await userService.SearchUsersAsync(search, page, pageSize, cancellationToken);
        logger.LogInformation("User search performed by {AdminUserId}.", User.FindFirstValue(ClaimTypes.NameIdentifier));
        return Ok(users);
    }

    [HttpGet("{id:guid}")]
    [Authorize]
    [ProducesResponseType<UserResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<UserResponse>> GetById(Guid id, CancellationToken cancellationToken)
    {
        if (!User.IsInRole("Admin")
            && !string.Equals(User.FindFirstValue(ClaimTypes.NameIdentifier), id.ToString(), StringComparison.OrdinalIgnoreCase))
        {
            return Forbid();
        }

        logger.LogInformation(
            "User {RequestedUserId} requested by {RequestingUserId}.",
            id,
            User.FindFirstValue(ClaimTypes.NameIdentifier));
        var user = await userService.GetUserByIdAsync(id, cancellationToken);
        if (user is null)
        {
            return NotFound(new { message = "User not found." });
        }

        return Ok(user);
    }
}
