using System.ComponentModel.DataAnnotations;

namespace ClinicManagement.Application.DTOs;

public class PatientSaveDto : IValidatableObject
{
    [Required, StringLength(100, MinimumLength = 2)]
    public string FullName { get; set; } = string.Empty;
    [Required, StringLength(25), Phone]
    public string Phone { get; set; } = string.Empty;
    [EmailAddress, StringLength(254)]
    public string? Email { get; set; }
    [DataType(DataType.Date)]
    public DateTime? DateOfBirth { get; set; }
    [StringLength(50)]
    public string? Gender { get; set; }
    [StringLength(250)]
    public string? Address { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        if ((FullName?.Trim().Length ?? 0) < 2)
            yield return new ValidationResult("Enter at least two characters for the name.", new[] { nameof(FullName) });
        if (DateOfBirth.HasValue && (DateOfBirth.Value.Date < new DateTime(1900, 1, 1) || DateOfBirth.Value.Date > DateTime.Today))
            yield return new ValidationResult("Birth date must be between 1900-01-01 and today.", new[] { nameof(DateOfBirth) });
    }
}
