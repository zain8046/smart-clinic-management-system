namespace ClinicManagement.Domain.Enums;

// The life of one arrival (one WalkIn). Numeric values are fixed because they are stored in SQL Server;
// never renumber an existing value.
public enum WalkInStatus
{
    Waiting = 1,         // checked in, waiting in the doctor's queue
    Called = 2,          // the doctor called this patient in
    InConsultation = 3,  // the doctor started the consultation (Module 5)
    Completed = 4,       // care finished (final)
    Absent = 5,          // was called but did not come; can rejoin the queue
    Cancelled = 6        // cancelled by reception with a reason (final)
}
