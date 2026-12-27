using ClinicManagement.Application.Common;
using ClinicManagement.Application.DTOs;
using ClinicManagement.Application.Interfaces;
using ClinicManagement.Application.Interfaces.Repositories;
using ClinicManagement.Application.Interfaces.Services;

namespace ClinicManagement.Application.Services;

public class QueueService(IQueueRepository queue, IDoctorRepository doctors, IClinicClock clock) : IQueueService
{
    private const string NoProfile = DoctorService.NoProfile;

    // Reception / Admin only (the controller enforces the role).
    public Task<OpResult<WalkInDto>> CheckInAsync(string userId, CheckInDto input) =>
        queue.CheckInAsync(input.PatientId, input.DoctorId, userId);

    public async Task<OpResult<List<WalkInDto>>> GetQueueAsync(string userId, bool isDoctor, DateOnly? date, int? doctorId, bool earlierOpen)
    {
        if (isDoctor)
        {
            // A doctor is restricted to their own queue, whatever doctorId was sent.
            var ownId = await doctors.GetDoctorIdByUserIdAsync(userId);
            if (doctorId.HasValue && doctorId != ownId)
                return OpResult<List<WalkInDto>>.Fail(Outcome.Forbidden, "Only your own queue is available.");
            doctorId = ownId;
            if (doctorId is null) return OpResult<List<WalkInDto>>.Fail(Outcome.Forbidden, NoProfile);
        }
        var rows = await queue.GetQueueAsync(earlierOpen ? clock.Today : date ?? clock.Today, doctorId, earlierOpen);
        return OpResult<List<WalkInDto>>.Ok(rows, "Queue retrieved successfully.");
    }

    public async Task<OpResult<WalkInDto>> CallNextAsync(string userId)
    {
        var doctorId = await doctors.GetDoctorIdByUserIdAsync(userId);
        if (doctorId is null) return OpResult<WalkInDto>.Fail(Outcome.Forbidden, NoProfile);
        return await queue.CallNextAsync(doctorId.Value);
    }

    public async Task<OpResult<WalkInDto>> MarkAbsentAsync(string userId, int walkInId, VersionedCommandDto input)
    {
        var doctorId = await doctors.GetDoctorIdByUserIdAsync(userId);
        if (doctorId is null) return OpResult<WalkInDto>.Fail(Outcome.Forbidden, NoProfile);
        return await queue.MarkAbsentAsync(doctorId.Value, walkInId, input.RowVersion);
    }

    public Task<OpResult<WalkInDto>> RejoinAsync(int walkInId, VersionedCommandDto input) =>
        queue.RejoinAsync(walkInId, input.RowVersion);

    public Task<OpResult<WalkInDto>> CancelAsync(string userId, int walkInId, CancelDto input) =>
        queue.CancelAsync(walkInId, userId, input.Reason.Trim(), input.RowVersion);

    public Task<OpResult<int>> CloseDayAsync(string userId, CloseDayDto input) =>
        queue.CloseDayAsync(input.DoctorId, userId, input.VisitDate);
}
