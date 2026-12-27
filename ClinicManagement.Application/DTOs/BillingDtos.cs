using System.ComponentModel.DataAnnotations;
using ClinicManagement.Domain.Enums;

namespace ClinicManagement.Application.DTOs;

// Reception sees who was treated and what is owed. Never the diagnosis or the medicines.
public class InvoiceSummaryDto
{
    public int Id { get; set; }
    public int WalkInId { get; set; }
    public int PatientId { get; set; }
    public string PatientName { get; set; } = string.Empty;
    public string DoctorName { get; set; } = string.Empty;
    public DateOnly VisitDate { get; set; }
    public int TokenNumber { get; set; }
    public decimal Amount { get; set; }
    public InvoiceStatus Status { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}

public class PaymentDto
{
    public int Id { get; set; }
    public decimal Amount { get; set; }
    public PaymentMethod Method { get; set; }
    public DateTime PaidAtUtc { get; set; }
    public string ReceivedByName { get; set; } = string.Empty;
}

public class InvoiceDetailDto : InvoiceSummaryDto
{
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();
    public PaymentDto? Payment { get; set; }   // null while unpaid, and for zero-fee invoices
}

// Who received the money and when are NOT here: the server fills those in.
public class PayDto
{
    [Range(typeof(decimal), "0", "1000000")] public decimal Amount { get; set; }
    public PaymentMethod Method { get; set; }
    [Required, MinLength(8), MaxLength(8)] public byte[] RowVersion { get; set; } = Array.Empty<byte>();
}
