using ClinicManagement.Domain.Enums;

namespace ClinicManagement.Domain.Entities;

// Money received for an invoice. Full payment only, so at most one Payment per Invoice (InvoiceId unique).
public class Payment
{
    public int Id { get; set; }

    public int InvoiceId { get; set; }
    public Invoice? Invoice { get; set; }

    public decimal Amount { get; set; }
    public PaymentMethod Method { get; set; }
    public DateTime PaidAtUtc { get; set; }

    // Identity user id of the staff member who recorded the payment. Set by the server, never by the browser.
    public string ReceivedByUserId { get; set; } = string.Empty;
}
