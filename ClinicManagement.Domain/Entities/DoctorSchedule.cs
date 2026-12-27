namespace ClinicManagement.Domain.Entities;

// One working period for one doctor on one clinic date (for example 09:00 to 13:00 on 2026-12-28).
// New arrivals are only accepted inside this period. DoctorId + WorkDate is unique.
public class DoctorSchedule
{
    public int Id { get; set; }

    public int DoctorId { get; set; }
    public Doctor? Doctor { get; set; }

    public DateOnly WorkDate { get; set; }
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }
}
