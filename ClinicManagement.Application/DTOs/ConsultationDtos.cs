using System.ComponentModel.DataAnnotations;
using ClinicManagement.Domain.Enums;

namespace ClinicManagement.Application.DTOs;

public class MedicineDto
{
    [Required, StringLength(150)] public string MedicineName { get; set; } = string.Empty;
    [Required, StringLength(80)] public string Dose { get; set; } = string.Empty;
    [Required, StringLength(80)] public string Frequency { get; set; } = string.Empty;
    [Required, StringLength(80)] public string Duration { get; set; } = string.Empty;
    [StringLength(250)] public string? Instructions { get; set; }
}

// A draft may be incomplete, so every clinical text field is optional here.
// "Complete" is what demands complaint and diagnosis.
public class ConsultationSaveDto
{
    [StringLength(1000)] public string? Complaint { get; set; }
    [StringLength(2000)] public string? Findings { get; set; }
    [StringLength(500)] public string? Diagnosis { get; set; }
    [StringLength(2000)] public string? Notes { get; set; }
    public List<MedicineDto> Medicines { get; set; } = new();
    [Required, MinLength(8), MaxLength(8)] public byte[] RowVersion { get; set; } = Array.Empty<byte>();
}

public class ConsultationDto
{
    public int Id { get; set; }
    public int WalkInId { get; set; }
    public int PatientId { get; set; }
    public string PatientName { get; set; } = string.Empty;
    public DateTime? PatientDateOfBirth { get; set; }
    public string? PatientGender { get; set; }
    public int DoctorId { get; set; }
    public string DoctorName { get; set; } = string.Empty;
    public string DoctorSpecialty { get; set; } = string.Empty;
    public DateOnly VisitDate { get; set; }
    public int TokenNumber { get; set; }
    public string? Complaint { get; set; }
    public string? Findings { get; set; }
    public string? Diagnosis { get; set; }
    public string? Notes { get; set; }
    public ConsultationStatus Status { get; set; }
    public DateTime StartedAtUtc { get; set; }
    public DateTime? CompletedAtUtc { get; set; }
    public int? InvoiceId { get; set; }
    public List<MedicineDto> Medicines { get; set; } = new();
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();
}

// One earlier, COMPLETED visit of the same patient.
public class HistoryItemDto
{
    public int ConsultationId { get; set; }
    public DateOnly VisitDate { get; set; }
    public string DoctorName { get; set; } = string.Empty;
    public string? Complaint { get; set; }
    public string? Findings { get; set; }
    public string? Diagnosis { get; set; }
    public string? Notes { get; set; }
    public List<MedicineDto> Medicines { get; set; } = new();
}

public class CompleteResultDto
{
    public int ConsultationId { get; set; }
    public int InvoiceId { get; set; }
    public decimal Amount { get; set; }
    public InvoiceStatus InvoiceStatus { get; set; }
}
