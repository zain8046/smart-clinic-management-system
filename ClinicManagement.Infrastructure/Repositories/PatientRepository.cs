using ClinicManagement.Application.Interfaces.Repositories;
using ClinicManagement.Domain.Entities;
using ClinicManagement.Domain.Enums;
using ClinicManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ClinicManagement.Infrastructure.Repositories;

public class PatientRepository : GenericRepository<Patient>, IPatientRepository
{
    public PatientRepository(ClinicDbContext context) : base(context) { }

    public Task<bool> HasVisitsAsync(int patientId) =>
        _context.WalkIns.AnyAsync(w => w.PatientId == patientId);

    private IQueryable<Patient> VisiblePatients(string? treatingUserId)
    {
        var query = _context.Patients.AsNoTracking();
        if (treatingUserId is null) return query;

        // EXISTS keeps one patient row even after multiple completed visits.
        return query.Where(p => _context.Consultations.Any(c =>
            c.Status == ConsultationStatus.Completed &&
            c.WalkIn!.PatientId == p.Id && c.WalkIn.Doctor!.UserId == treatingUserId));
    }

    public Task<Patient?> FindVisibleAsync(int id, string? treatingUserId) =>
        VisiblePatients(treatingUserId).SingleOrDefaultAsync(p => p.Id == id);

    public async Task<IEnumerable<Patient>> SearchAsync(string? term, string? treatingUserId)
    {
        var query = VisiblePatients(treatingUserId);
        if (!string.IsNullOrWhiteSpace(term))
        {
            term = term.Trim();
            int.TryParse(term, out var id);
            query = query.Where(p => p.Id == id || p.FullName.Contains(term) || p.Phone.Contains(term));
        }
        return await query.OrderBy(p => p.FullName).ThenBy(p => p.Id).ToListAsync();
    }
}
