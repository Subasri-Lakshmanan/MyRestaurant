using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MyRestApi.Models;

public class User
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.None)]
    public Guid UserId { get; set; } = Guid.NewGuid();

    [Required(ErrorMessage = "First name is required.")]
    [StringLength(40, MinimumLength = 2)]
    public string FirstName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Last name is required.")]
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
    [CustomValidation(typeof(User), nameof(ValidateDateOfBirth))]
    public DateOnly DateOfBirth { get; set; }

    public static ValidationResult? ValidateDateOfBirth(DateOnly dateOfBirth, ValidationContext context)
    {
        return dateOfBirth == default || dateOfBirth > DateOnly.FromDateTime(DateTime.UtcNow)
            ? new ValidationResult("Date of birth must be a valid date in the past.")
            : ValidationResult.Success;
    }

    [Required]
    [StringLength(512)]
    public string PasswordHash { get; set; } = string.Empty;

    [StringLength(64)]
    public string SecurityStamp { get; set; } = Guid.NewGuid().ToString("N");

    public bool EmailConfirmed { get; set; }

    public bool PhoneNumberConfirmed { get; set; }

    public bool IsActive { get; set; } = true;

    [Range(0, int.MaxValue)]
    public int AccessFailedCount { get; set; }

    public DateTimeOffset? LockoutEndUtc { get; set; }

    [Required]
    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset? UpdatedAtUtc { get; set; }

    [Timestamp]
    public byte[] RowVersion { get; set; } = [];

    public ICollection<UserRole> UserRoles { get; set; } = new List<UserRole>();
}
