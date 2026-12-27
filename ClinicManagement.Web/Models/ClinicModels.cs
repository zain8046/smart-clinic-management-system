using System.ComponentModel.DataAnnotations;

namespace ClinicManagement.Web.Models;

// Web-side copies of the API's DTOs. The Web project never references the API project: it only
// reads JSON. So enums arrive as text ("Waiting") and row versions as base64 text, which we just
// hand back unchanged when we post a command.

public class DoctorVm
{
    public int Id { get; set; }
    public string UserId { get; set; } = "";
    public string FullName { get; set; } = "";
    public string Specialty { get; set; } = "";
    public decimal ConsultationFee { get; set; }
    public bool IsActive { get; set; }
    public TimeOnly? TodayStart { get; set; }
    public TimeOnly? TodayEnd { get; set; }
    public bool CanCheckIn { get; set; }
    public int TodayWaiting { get; set; }
}

public class StaffOptionVm
{
    public string UserId { get; set; } = "";
    public string FullName { get; set; } = "";
    public string Email { get; set; } = "";
}

public class DoctorInput
{
    public string UserId { get; set; } = "";
    [Required, StringLength(100, MinimumLength = 2)] public string Specialty { get; set; } = "";
    [Range(0, 1000000)] public decimal ConsultationFee { get; set; }
    public bool IsActive { get; set; } = true;
}

public class ScheduleVm
{
    public int Id { get; set; }
    public int DoctorId { get; set; }
    public string DoctorName { get; set; } = "";
    public DateOnly WorkDate { get; set; }
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }
    public bool HasVisits { get; set; }
}

public class ScheduleInput
{
    [Required] public DateOnly? WorkDate { get; set; }
    [Required] public TimeOnly? StartTime { get; set; }
    [Required] public TimeOnly? EndTime { get; set; }
}

public class WalkInVm
{
    public int Id { get; set; }
    public int PatientId { get; set; }
    public string PatientName { get; set; } = "";
    public int DoctorId { get; set; }
    public string DoctorName { get; set; } = "";
    public DateOnly VisitDate { get; set; }
    public int TokenNumber { get; set; }
    public int QueueOrder { get; set; }
    public string Status { get; set; } = "";
    public DateTime ArrivedAtUtc { get; set; }
    public DateTime? CalledAtUtc { get; set; }
    public string? CancellationReason { get; set; }
    public int? ConsultationId { get; set; }
    public string RowVersion { get; set; } = "";
}

public class MedicineVm
{
    public string MedicineName { get; set; } = "";
    public string Dose { get; set; } = "";
    public string Frequency { get; set; } = "";
    public string Duration { get; set; } = "";
    public string? Instructions { get; set; }
}

public class ConsultationVm
{
    public int Id { get; set; }
    public int WalkInId { get; set; }
    public int PatientId { get; set; }
    public string PatientName { get; set; } = "";
    public DateTime? PatientDateOfBirth { get; set; }
    public string? PatientGender { get; set; }
    public string DoctorSpecialty { get; set; } = "";
    public int DoctorId { get; set; }
    public string DoctorName { get; set; } = "";
    public DateOnly VisitDate { get; set; }
    public int TokenNumber { get; set; }
    public string? Complaint { get; set; }
    public string? Findings { get; set; }
    public string? Diagnosis { get; set; }
    public string? Notes { get; set; }
    public string Status { get; set; } = "";
    public DateTime StartedAtUtc { get; set; }
    public DateTime? CompletedAtUtc { get; set; }
    public int? InvoiceId { get; set; }
    public List<MedicineVm> Medicines { get; set; } = new();
    public string RowVersion { get; set; } = "";
}

public class ConsultationInput
{
    [StringLength(1000)] public string? Complaint { get; set; }
    [StringLength(2000)] public string? Findings { get; set; }
    [StringLength(500)] public string? Diagnosis { get; set; }
    [StringLength(2000)] public string? Notes { get; set; }
    public List<MedicineVm> Medicines { get; set; } = new();
    public string RowVersion { get; set; } = "";
}

public class HistoryItemVm
{
    public int ConsultationId { get; set; }
    public DateOnly VisitDate { get; set; }
    public string DoctorName { get; set; } = "";
    public string? Complaint { get; set; }
    public string? Findings { get; set; }
    public string? Diagnosis { get; set; }
    public string? Notes { get; set; }
    public List<MedicineVm> Medicines { get; set; } = new();
}

public class CompleteResultVm
{
    public int ConsultationId { get; set; }
    public int InvoiceId { get; set; }
    public decimal Amount { get; set; }
    public string InvoiceStatus { get; set; } = "";
}

public class PaymentVm
{
    public int Id { get; set; }
    public decimal Amount { get; set; }
    public string Method { get; set; } = "";
    public DateTime PaidAtUtc { get; set; }
    public string ReceivedByName { get; set; } = "";
}

public class InvoiceVm
{
    public int Id { get; set; }
    public int WalkInId { get; set; }
    public int PatientId { get; set; }
    public string PatientName { get; set; } = "";
    public string DoctorName { get; set; } = "";
    public DateOnly VisitDate { get; set; }
    public int TokenNumber { get; set; }
    public decimal Amount { get; set; }
    public string Status { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; }
    public string RowVersion { get; set; } = "";   // only filled by the detail endpoint
    public PaymentVm? Payment { get; set; }
}

// Small helper so every page shows times the same way. The API sends UTC; the clinic computer shows local time.
public static class Fmt
{
    public static TimeZoneInfo Zone { get; set; } = TimeZoneInfo.FindSystemTimeZoneById("Asia/Karachi");
    public static DateOnly Today => DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, Zone));
    public static string Local(DateTime? utc) => utc is null ? "" :
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc.Value, DateTimeKind.Utc), Zone).ToString("dd MMM yyyy, HH:mm");
    public static string Time(TimeOnly? t) => t is null ? "" : t.Value.ToString("HH:mm");
    public static string Money(decimal d) => "PKR " + d.ToString("N2");
    public static string Badge(string status) => status switch
    {
        "Waiting" => "bg-secondary", "Called" => "bg-info text-dark", "InConsultation" => "bg-primary",
        "Completed" or "Paid" => "bg-success", "Absent" => "bg-warning text-dark", "Cancelled" => "bg-dark",
        "Unpaid" => "bg-danger", "Draft" => "bg-warning text-dark", _ => "bg-light text-dark"
    };
}
