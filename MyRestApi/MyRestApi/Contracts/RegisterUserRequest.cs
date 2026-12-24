using System.ComponentModel.DataAnnotations;

namespace MyRestApi.Contracts;

public class RegisterUserRequest : IValidatableObject
{
    [Required]
    [StringLength(40, MinimumLength = 2)]
    public string FirstName { get; set; } = string.Empty;

    [Required]
    [StringLength(40, MinimumLength = 2)]
    public string LastName { get; set; } = string.Empty;

    [Required]
    [Phone]
    [StringLength(25)]
    public string PhoneNumber { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    [StringLength(254)]
    public string Email { get; set; } = string.Empty;

    [Required]
    [DataType(DataType.Date)]
    public DateOnly DateOfBirth { get; set; }

    [Required]
    [DataType(DataType.Password)]
    [StringLength(128, MinimumLength = 12)]
    public string Password { get; set; } = string.Empty;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (FirstName.Trim().Length < 2)
        {
            yield return new ValidationResult("First name must contain at least 2 non-whitespace characters.", [nameof(FirstName)]);
        }

        if (LastName.Trim().Length < 2)
        {
            yield return new ValidationResult("Last name must contain at least 2 non-whitespace characters.", [nameof(LastName)]);
        }

        if (DateOfBirth == default || DateOfBirth >= DateOnly.FromDateTime(DateTime.UtcNow))
        {
            yield return new ValidationResult("Date of birth must be a valid date in the past.", [nameof(DateOfBirth)]);
        }
    }
}
