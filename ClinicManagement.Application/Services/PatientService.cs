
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

    public async Task<ApiResponse<IEnumerable<PatientDto>>> GetAllPatientsAsync(string? term, string? treatingUserId)
    {
        var patients = await _patientRepository.SearchAsync(term, treatingUserId);

        var patientDtos = _mapper.Map<IEnumerable<PatientDto>>(patients);

        return ApiResponse<IEnumerable<PatientDto>>.CreateSuccess(patientDtos, "Patients retrieved successfully.");
    }

    public async Task<ApiResponse<PatientDto>> GetPatientByIdAsync(int id, string? treatingUserId)
    {
        var patient = await _patientRepository.FindVisibleAsync(id, treatingUserId);

        if (patient is null)
        {
            return ApiResponse<PatientDto>.CreateFailure("Patient not found.");
        }

        var patientDto = _mapper.Map<PatientDto>(patient);

        return ApiResponse<PatientDto>.CreateSuccess(patientDto, "Patient retrieved successfully.");
    }

    public async Task<ApiResponse<PatientDto>> CreatePatientAsync(PatientSaveDto patientDto)
    {
        var patient = _mapper.Map<Patient>(patientDto);

        patient.CreatedAtUtc = DateTime.UtcNow;

        await _patientRepository.AddAsync(patient);
        await _patientRepository.SaveChangesAsync();

        var resultDto = _mapper.Map<PatientDto>(patient);

        return ApiResponse<PatientDto>.CreateSuccess(resultDto, "Patient created successfully.");
    }

    public async Task<ApiResponse<PatientDto>> UpdatePatientAsync(
        int id,
        PatientSaveDto patientDto)
    {
        var patient = await _patientRepository.GetByIdAsync(id);

        if (patient is null)
        {
            return ApiResponse<PatientDto>.CreateFailure("Patient not found.");
        }

        _mapper.Map(patientDto, patient);

        _patientRepository.Update(patient);

        await _patientRepository.SaveChangesAsync();

        var resultDto = _mapper.Map<PatientDto>(patient);

        return ApiResponse<PatientDto>.CreateSuccess(resultDto, "Patient updated successfully.");
    }

    public async Task<OpResult<bool>> DeletePatientAsync(int id)
    {
        var patient = await _patientRepository.GetByIdAsync(id);

        if (patient is null)
        {
            return OpResult<bool>.Fail(Outcome.NotFound, "Patient not found.");
        }

        if (await _patientRepository.HasVisitsAsync(id))
            return OpResult<bool>.Fail(Outcome.Conflict, "This patient has a visit history and cannot be deleted.");

        _patientRepository.Delete(patient);

        await _patientRepository.SaveChangesAsync();

        return OpResult<bool>.Ok(true, "Patient deleted successfully.");
    }
}
