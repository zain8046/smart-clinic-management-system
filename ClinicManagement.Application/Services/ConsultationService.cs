using ClinicManagement.Application.Common;
using ClinicManagement.Application.DTOs;
using ClinicManagement.Application.Interfaces.Repositories;
using ClinicManagement.Application.Interfaces.Services;

namespace ClinicManagement.Application.Services;

// Every method first turns the signed-in account into that doctor's profile id.
// The repository then refuses any consultation or visit that belongs to a different doctor.
public class ConsultationService(IConsultationRepository consultations, IDoctorRepository doctors) : IConsultationService
{
    private async Task<int?> DoctorIdAsync(string userId) => await doctors.GetDoctorIdByUserIdAsync(userId);

    public async Task<OpResult<ConsultationDto>> StartAsync(string userId, int walkInId)
    {
        var id = await DoctorIdAsync(userId);
        if (id is null) return OpResult<ConsultationDto>.Fail(Outcome.Forbidden, DoctorService.NoProfile);
        return await consultations.StartAsync(id.Value, walkInId);
    }

    public async Task<OpResult<ConsultationDto>> GetAsync(string userId, int consultationId)
    {
        var id = await DoctorIdAsync(userId);
        if (id is null) return OpResult<ConsultationDto>.Fail(Outcome.Forbidden, DoctorService.NoProfile);
        return await consultations.GetAsync(id.Value, consultationId);
    }

    public async Task<OpResult<List<HistoryItemDto>>> GetHistoryAsync(string userId, int consultationId)
    {
        var id = await DoctorIdAsync(userId);
        if (id is null) return OpResult<List<HistoryItemDto>>.Fail(Outcome.Forbidden, DoctorService.NoProfile);
        return await consultations.GetHistoryAsync(id.Value, consultationId);
    }

    public async Task<OpResult<ConsultationDto>> SaveDraftAsync(string userId, int consultationId, ConsultationSaveDto input)
    {
        var id = await DoctorIdAsync(userId);
        if (id is null) return OpResult<ConsultationDto>.Fail(Outcome.Forbidden, DoctorService.NoProfile);
        return await consultations.SaveDraftAsync(id.Value, consultationId, input);
    }

    public async Task<OpResult<CompleteResultDto>> CompleteAsync(string userId, int consultationId, byte[] rowVersion)
    {
        var id = await DoctorIdAsync(userId);
        if (id is null) return OpResult<CompleteResultDto>.Fail(Outcome.Forbidden, DoctorService.NoProfile);
        return await consultations.CompleteAsync(id.Value, consultationId, rowVersion);
    }
}
