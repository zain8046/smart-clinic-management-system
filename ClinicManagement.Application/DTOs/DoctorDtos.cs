using System.ComponentModel.DataAnnotations;

namespace ClinicManagement.Application.DTOs;

public class DoctorDto
{
    public int Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;   // from the Identity account
    public string Specialty { get; set; } = string.Empty;
    public decimal ConsultationFee { get; set; }
    public bool IsActive { get; set; }

    // Today's working period and queue size, so reception can see them while checking a patient in.
    public TimeOnly? TodayStart { get; set; }
    public TimeOnly? TodayEnd { get; set; }
    public bool CanCheckIn { get; set; }
    public int TodayWaiting { get; set; }
}

public abstract class DoctorFields : IValidatableObject
{
    [Required, StringLength(100, MinimumLength = 2)] public string Specialty { get; set; } = string.Empty;
    [Range(typeof(decimal), "0", "1000000")] public decimal ConsultationFee { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        if (Specialty?.Trim().Length < 2)
            yield return new ValidationResult("Enter a specialty of at least two characters.");
        if (decimal.Round(ConsultationFee, 2) != ConsultationFee)
            yield return new ValidationResult("Use no more than two decimal places for the fee.");
    }
}

// An existing Doctor-role account that has no doctor profile yet.
public class StaffOptionDto
{
    public string UserId { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
}

public class DoctorCreateDto : DoctorFields
{
    [Required] public string UserId { get; set; } = string.Empty;
}

// UserId is deliberately absent: the link between a profile and an account never changes.
public class DoctorUpdateDto : DoctorFields
{
    public bool IsActive { get; set; }
}

// The doctor never sends a DoctorId: the server works it out from the signed-in account.
public class ScheduleCreateDto : IValidatableObject
{
    public DateOnly WorkDate { get; set; }
    [System.Text.Json.Serialization.JsonRequired] public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        if (StartTime.Ticks % TimeSpan.TicksPerMinute != 0 || EndTime.Ticks % TimeSpan.TicksPerMinute != 0)
            yield return new ValidationResult("Choose working hours in whole minutes.");
        if (EndTime <= StartTime)
            yield return new ValidationResult("The end time must be after the start time.", new[] { nameof(EndTime) });
    }
}

public class ScheduleDto
{
    public int Id { get; set; }
    public int DoctorId { get; set; }
    public string DoctorName { get; set; } = string.Empty;
    public DateOnly WorkDate { get; set; }
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }
    public bool HasVisits { get; set; }   // once true, the period is locked
}
