
using AutoMapper;
using ClinicManagement.Application.Common;
using ClinicManagement.Application.DTOs;
using ClinicManagement.Application.Interfaces.Repositories;
using ClinicManagement.Application.Interfaces.Services;
using ClinicManagement.Domain.Entities;

namespace ClinicManagement.Application.Services;

public class PatientService : IPatientService
{
    private readonly IPatientRepository _patientRepository;
    private readonly IMapper _mapper;

    public PatientService(
        IPatientRepository patientRepository,
        IMapper mapper)
    {
        _patientRepository = patientRepository;
        _mapper = mapper;
    }

    public async Task<ApiResponse<IEnumerable<PatientDto>>> GetAllPatientsAsync(string? term = null)
    {
        var patients = await _patientRepository.SearchAsync(term);

        var patientDtos = _mapper.Map<IEnumerable<PatientDto>>(patients);

        return new ApiResponse<IEnumerable<PatientDto>>
        {
            Success = true,
            Message = "Patients retrieved successfully.",
            Data = patientDtos
        };
    }

    public async Task<ApiResponse<PatientDto>> GetPatientByIdAsync(int id)
    {
        var patient = await _patientRepository.GetByIdAsync(id);

        if (patient is null)
        {
            return new ApiResponse<PatientDto>
            {
                Success = false,
                Message = "Patient not found.",
                Data = null
            };
        }

        var patientDto = _mapper.Map<PatientDto>(patient);

        return new ApiResponse<PatientDto>
        {
            Success = true,
            Message = "Patient retrieved successfully.",
            Data = patientDto
        };
    }

    public async Task<ApiResponse<PatientDto>> CreatePatientAsync(PatientSaveDto patientDto)
    {
        var patient = _mapper.Map<Patient>(patientDto);

        patient.CreatedAtUtc = DateTime.UtcNow;

        await _patientRepository.AddAsync(patient);
        await _patientRepository.SaveChangesAsync();

        var resultDto = _mapper.Map<PatientDto>(patient);

        return new ApiResponse<PatientDto>
        {
            Success = true,
            Message = "Patient created successfully.",
            Data = resultDto
        };
    }

    public async Task<ApiResponse<PatientDto>> UpdatePatientAsync(
        int id,
        PatientSaveDto patientDto)
    {
        var patient = await _patientRepository.GetByIdAsync(id);

        if (patient is null)
        {
            return new ApiResponse<PatientDto>
            {
                Success = false,
                Message = "Patient not found.",
                Data = null
            };
        }

        _mapper.Map(patientDto, patient);

        _patientRepository.Update(patient);

        await _patientRepository.SaveChangesAsync();

        var resultDto = _mapper.Map<PatientDto>(patient);

        return new ApiResponse<PatientDto>
        {
            Success = true,
            Message = "Patient updated successfully.",
            Data = resultDto
        };
    }

    public async Task<ApiResponse<bool>> DeletePatientAsync(int id)
    {
        var patient = await _patientRepository.GetByIdAsync(id);

        if (patient is null)
        {
            return new ApiResponse<bool>
            {
                Success = false,
                Message = "Patient not found.",
                Data = false
            };
        }

        _patientRepository.Delete(patient);

        await _patientRepository.SaveChangesAsync();

        return new ApiResponse<bool>
        {
            Success = true,
            Message = "Patient deleted successfully.",
            Data = true
        };
    }
}
