namespace ClinicManagement.Application.Interfaces;

// One source of truth for "today" and "now" in the clinic's own time zone.
// Business rules (working hours, token numbering per day) must never use the browser's clock.
public interface IClinicClock
{
    DateOnly Today { get; }
    TimeOnly Now { get; }
    DateTime UtcNow { get; }
}
