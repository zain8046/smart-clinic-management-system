
using ClinicManagement.Application.Common;
using ClinicManagement.Application.DTOs;

namespace ClinicManagement.Application.Interfaces.Services;

public interface IPatientService
{
    Task<ApiResponse<IEnumerable<PatientDto>>> GetAllPatientsAsync(string? term = null);

    Task<ApiResponse<PatientDto>> GetPatientByIdAsync(int id);

    Task<ApiResponse<PatientDto>> CreatePatientAsync(PatientSaveDto patientDto);

    Task<ApiResponse<PatientDto>> UpdatePatientAsync(int id, PatientSaveDto patientDto);

    Task<ApiResponse<bool>> DeletePatientAsync(int id);
}
