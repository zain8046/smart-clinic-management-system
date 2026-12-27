using System.ComponentModel.DataAnnotations;
using ClinicManagement.Domain.Enums;

namespace ClinicManagement.Application.DTOs;

// Reception chooses who and which doctor. Date, time, token and status are decided by the server.
public class CheckInDto
{
    [Range(1, int.MaxValue)] public int PatientId { get; set; }
    [Range(1, int.MaxValue)] public int DoctorId { get; set; }
}

// Queue information only. It never carries diagnosis, notes or medicines.
public class WalkInDto
{
    public int Id { get; set; }
    public int PatientId { get; set; }
    public string PatientName { get; set; } = string.Empty;
    public int DoctorId { get; set; }
    public string DoctorName { get; set; } = string.Empty;
    public DateOnly VisitDate { get; set; }
    public int TokenNumber { get; set; }
    public int QueueOrder { get; set; }
    public WalkInStatus Status { get; set; }
    public DateTime ArrivedAtUtc { get; set; }
    public DateTime? CalledAtUtc { get; set; }
    public string? CancellationReason { get; set; }
    public int? ConsultationId { get; set; }   // set once the consultation has been started
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();
}

// Sent with commands on one visit so a stale screen cannot overwrite newer changes.
public class VersionedCommandDto
{
    [Required, MinLength(8), MaxLength(8)] public byte[] RowVersion { get; set; } = Array.Empty<byte>();
}

public class CancelDto
{
    [Required, StringLength(250, MinimumLength = 3)] public string Reason { get; set; } = string.Empty;
    [Required, MinLength(8), MaxLength(8)] public byte[] RowVersion { get; set; } = Array.Empty<byte>();
}

public class CloseDayDto
{
    [System.Text.Json.Serialization.JsonRequired] public DateOnly VisitDate { get; set; }
    [Range(1, int.MaxValue)] public int DoctorId { get; set; }
}
