using ClinicManagement.Application.Interfaces.Repositories;
using ClinicManagement.Domain.Entities;
using ClinicManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ClinicManagement.Infrastructure.Repositories;

public class PatientRepository : GenericRepository<Patient>, IPatientRepository
{
    public PatientRepository(ClinicDbContext context) : base(context) { }

    public Task<bool> HasVisitsAsync(int patientId) =>
        _context.WalkIns.AnyAsync(w => w.PatientId == patientId);

    public async Task<IEnumerable<Patient>> SearchAsync(string? term)
    {
        var query = _context.Patients.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(term))
        {
            term = term.Trim();
            int.TryParse(term, out var id);
            query = query.Where(p => p.Id == id || p.FullName.Contains(term) || p.Phone.Contains(term));
        }
        return await query.OrderBy(p => p.FullName).ThenBy(p => p.Id).ToListAsync();
    }
}
