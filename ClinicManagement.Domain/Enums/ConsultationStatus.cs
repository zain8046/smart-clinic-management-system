namespace ClinicManagement.Domain.Enums;

public enum ConsultationStatus
{
    Draft = 1,      // doctor is still writing; can be edited
    Completed = 2   // final; read-only
}
