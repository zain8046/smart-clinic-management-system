
using ClinicManagement.Application.Common;
using ClinicManagement.Application.DTOs;

namespace ClinicManagement.Application.Interfaces.Services;

public interface IPatientService
{
    Task<ApiResponse<IEnumerable<PatientDto>>> GetAllPatientsAsync(string? term, string? treatingUserId);

    Task<ApiResponse<PatientDto>> GetPatientByIdAsync(int id, string? treatingUserId);

    Task<ApiResponse<PatientDto>> CreatePatientAsync(PatientSaveDto patientDto);

    Task<ApiResponse<PatientDto>> UpdatePatientAsync(int id, PatientSaveDto patientDto);

    Task<OpResult<bool>> DeletePatientAsync(int id);
}
