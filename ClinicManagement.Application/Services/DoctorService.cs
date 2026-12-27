using ClinicManagement.Application.Common;
using ClinicManagement.Application.DTOs;
using ClinicManagement.Application.Interfaces;
using ClinicManagement.Application.Interfaces.Repositories;
using ClinicManagement.Application.Interfaces.Services;

namespace ClinicManagement.Application.Services;

public class DoctorService(IDoctorRepository doctors, IClinicClock clock) : IDoctorService
{
    internal const string NoProfile = "No doctor profile is linked to your account. Ask an administrator to create one.";

    public async Task<OpResult<List<DoctorDto>>> ListAsync(bool includeInactive) =>
        OpResult<List<DoctorDto>>.Ok(await doctors.ListAsync(includeInactive), "Doctors retrieved successfully.");

    public async Task<OpResult<List<StaffOptionDto>>> GetStaffOptionsAsync() =>
        OpResult<List<StaffOptionDto>>.Ok(await doctors.GetUnlinkedDoctorAccountsAsync(), "Doctor accounts without a profile.");

    public Task<OpResult<DoctorDto>> CreateAsync(DoctorCreateDto input) => doctors.CreateAsync(input);

    public Task<OpResult<DoctorDto>> UpdateAsync(int id, DoctorUpdateDto input) => doctors.UpdateAsync(id, input);

    // The doctor is found from the signed-in account (JWT 'sub'), never from a value the browser sends.
    public async Task<OpResult<ScheduleDto>> CreateScheduleAsync(string userId, ScheduleCreateDto input)
    {
        var doctorId = await doctors.GetDoctorIdByUserIdAsync(userId);
        if (doctorId is null) return OpResult<ScheduleDto>.Fail(Outcome.Forbidden, NoProfile);
        return await doctors.CreateScheduleAsync(doctorId.Value, input);
    }

    public async Task<OpResult<ScheduleDto>> UpdateScheduleAsync(string userId, int scheduleId, ScheduleCreateDto input)
    {
        var doctorId = await doctors.GetDoctorIdByUserIdAsync(userId);
        if (doctorId is null) return OpResult<ScheduleDto>.Fail(Outcome.Forbidden, NoProfile);
        return await doctors.UpdateScheduleAsync(doctorId.Value, scheduleId, input);
    }

    public async Task<OpResult<List<ScheduleDto>>> ListSchedulesAsync(string userId, bool isDoctor, int? doctorId, DateOnly? from)
    {
        if (isDoctor)
        {
            // A doctor can only ever see their own periods, whatever doctorId was sent.
            doctorId = await doctors.GetDoctorIdByUserIdAsync(userId);
            if (doctorId is null) return OpResult<List<ScheduleDto>>.Fail(Outcome.Forbidden, NoProfile);
        }
        else if (doctorId is null)
        {
            return OpResult<List<ScheduleDto>>.Fail(Outcome.BadRequest, "Choose a doctor.");
        }
        var list = await doctors.ListSchedulesAsync(doctorId.Value, from ?? clock.Today);
        return OpResult<List<ScheduleDto>>.Ok(list, "Working periods retrieved successfully.");
    }
}
