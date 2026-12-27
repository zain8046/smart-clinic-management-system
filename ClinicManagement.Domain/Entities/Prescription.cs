namespace ClinicManagement.Domain.Entities;

// ONE medicine line. A prescription on paper is simply all the lines of one consultation.
public class Prescription
{
    public int Id { get; set; }

    public int ConsultationId { get; set; }
    public Consultation? Consultation { get; set; }

    public string MedicineName { get; set; } = string.Empty;
    public string Dose { get; set; } = string.Empty;
    public string Frequency { get; set; } = string.Empty;
    public string Duration { get; set; } = string.Empty;
    public string? Instructions { get; set; }

    // Keeps the lines in the order the doctor typed them.
    public int SortOrder { get; set; }
}
