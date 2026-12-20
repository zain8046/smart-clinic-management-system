
using ClinicManagement.Domain.Entities;

namespace ClinicManagement.Application.Interfaces.Repositories;

public interface IPatientRepository : IGenericRepository<Patient>
{
    Task<IEnumerable<Patient>> SearchAsync(string? term);
}
