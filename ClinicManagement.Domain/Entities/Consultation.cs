using ClinicManagement.Domain.Enums;

namespace ClinicManagement.Domain.Entities;

// The clinical record of one visit. Exactly one per WalkIn (WalkInId is unique).
// Patient and doctor are reached through WalkIn, so they are not repeated here.
public class Consultation
{
    public int Id { get; set; }

    public int WalkInId { get; set; }
    public WalkIn? WalkIn { get; set; }

    public string? Complaint { get; set; }
    public string? Findings { get; set; }
    public string? Diagnosis { get; set; }
    public string? Notes { get; set; }

    public ConsultationStatus Status { get; set; } = ConsultationStatus.Draft;

    public DateTime StartedAtUtc { get; set; }
    public DateTime? CompletedAtUtc { get; set; }
    public DateTime UpdatedAtUtc { get; set; }

    public byte[] RowVersion { get; set; } = Array.Empty<byte>();

    public List<Prescription> Prescriptions { get; set; } = new();

    public Invoice? Invoice { get; set; }
}
