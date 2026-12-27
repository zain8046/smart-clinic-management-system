using ClinicManagement.Application.Interfaces;
using Microsoft.Extensions.Configuration;

namespace ClinicManagement.Infrastructure.Persistence;

// "Today" and "now" in the clinic's own time zone. Set Clinic:TimeZoneId in configuration to change it.
// Windows and Linux name time zones differently, so we try the configured id and then both Pakistan names.
public class ClinicClock : IClinicClock
{
    private readonly TimeZoneInfo _zone;

    public ClinicClock(IConfiguration configuration)
    {
        string?[] candidates = [configuration["Clinic:TimeZoneId"], "Pakistan Standard Time", "Asia/Karachi"];
        _zone = TimeZoneInfo.Utc;
        foreach (var id in candidates.Where(c => !string.IsNullOrWhiteSpace(c)))
        {
            try { _zone = TimeZoneInfo.FindSystemTimeZoneById(id!); break; }
            catch (TimeZoneNotFoundException) { }
            catch (InvalidTimeZoneException) { }
        }
    }

    private DateTime Local => TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, _zone);

    public DateOnly Today => DateOnly.FromDateTime(Local);
    public TimeOnly Now => TimeOnly.FromDateTime(Local);
    public DateTime UtcNow => DateTime.UtcNow;
}
