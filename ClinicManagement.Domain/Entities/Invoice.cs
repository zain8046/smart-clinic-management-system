using ClinicManagement.Domain.Enums;

namespace ClinicManagement.Domain.Entities;

// The bill created when a consultation is completed. One per consultation (ConsultationId is unique,
// which is what prevents charging the same visit twice).
public class Invoice
{
    public int Id { get; set; }

    public int ConsultationId { get; set; }
    public Consultation? Consultation { get; set; }

    // Snapshot of the doctor's fee at the moment of completion. Later fee changes never touch it.
    public decimal Amount { get; set; }

    public InvoiceStatus Status { get; set; } = InvoiceStatus.Unpaid;

    public DateTime CreatedAtUtc { get; set; }

    public byte[] RowVersion { get; set; } = Array.Empty<byte>();

    public Payment? Payment { get; set; }
}
