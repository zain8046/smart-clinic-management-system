using ClinicManagement.Domain.Enums;

namespace ClinicManagement.Domain.Entities;

// One arrival: "this patient came to see this doctor on this date".
// Patient = the person (permanent). WalkIn = one visit (new row every time they come).
public class WalkIn
{
    public int Id { get; set; }

    public int PatientId { get; set; }
    public Patient? Patient { get; set; }

    public int DoctorId { get; set; }
    public Doctor? Doctor { get; set; }

    public int DoctorScheduleId { get; set; }
    public DoctorSchedule? DoctorSchedule { get; set; }

    public DateOnly VisitDate { get; set; }

    // Printed reference number. Starts at 1 for each doctor each day. Never reused, never renumbered.
    public int TokenNumber { get; set; }

    // Real position in the waiting line. Normally equals the token, but a patient who returns
    // after being absent gets a new, larger QueueOrder while keeping the same token.
    public int QueueOrder { get; set; }

    public WalkInStatus Status { get; set; } = WalkInStatus.Waiting;

    public DateTime ArrivedAtUtc { get; set; }
    public string CreatedByUserId { get; set; } = string.Empty;

    public DateTime? CalledAtUtc { get; set; }
    public DateTime? RejoinedAtUtc { get; set; }
    public DateTime? CancelledAtUtc { get; set; }
    public string? CancelledByUserId { get; set; }
    public string? CancellationReason { get; set; }

    // SQL Server rowversion: changes automatically on every update. Used to detect stale screens.
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();

    public Consultation? Consultation { get; set; }
}
