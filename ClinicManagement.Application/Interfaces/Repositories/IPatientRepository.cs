
using ClinicManagement.Domain.Entities;

namespace ClinicManagement.Application.Interfaces.Repositories;

public interface IPatientRepository : IGenericRepository<Patient>
{
    Task<bool> HasVisitsAsync(int patientId);
    Task<IEnumerable<Patient>> SearchAsync(string? term);
}
