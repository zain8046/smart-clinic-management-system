
using ClinicManagement.Domain.Entities;

namespace ClinicManagement.Application.Interfaces.Repositories;

public interface IPatientRepository : IGenericRepository<Patient>
{
    Task<bool> HasVisitsAsync(int patientId);
    Task<Patient?> FindVisibleAsync(int id, string? treatingUserId);
    Task<IEnumerable<Patient>> SearchAsync(string? term, string? treatingUserId);
}
