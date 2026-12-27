namespace ClinicManagement.Domain.Entities;

// A doctor's clinic profile. The login lives in Identity; UserId is the link to that account.
// The doctor's display name is NOT stored here: it comes from the Identity account's FullName.
public class Doctor
{
    public int Id { get; set; }

    // Identity user id (string). Unique: one account can have only one doctor profile.
    public string UserId { get; set; } = string.Empty;

    public string Specialty { get; set; } = string.Empty;

    public decimal ConsultationFee { get; set; }

    public bool IsActive { get; set; } = true;

    public List<DoctorSchedule> Schedules { get; set; } = new();

    public List<WalkIn> WalkIns { get; set; } = new();
}
