using ClinicManagement.Application.Common;
using ClinicManagement.Application.DTOs;

namespace ClinicManagement.Application.Interfaces.Services;

// The API talks to these. A "userId" is always the JWT 'sub' claim read on the server:
// the server decides who is calling, never a value sent by the browser.

public interface IDoctorService
{
    Task<OpResult<List<DoctorDto>>> ListAsync(bool includeInactive);
    Task<OpResult<List<StaffOptionDto>>> GetStaffOptionsAsync();
    Task<OpResult<DoctorDto>> CreateAsync(DoctorCreateDto input);
    Task<OpResult<DoctorDto>> UpdateAsync(int id, DoctorUpdateDto input);
    Task<OpResult<ScheduleDto>> CreateScheduleAsync(string userId, ScheduleCreateDto input);
    Task<OpResult<ScheduleDto>> UpdateScheduleAsync(string userId, int scheduleId, ScheduleCreateDto input);
    Task<OpResult<List<ScheduleDto>>> ListSchedulesAsync(string userId, bool isDoctor, int? doctorId, DateOnly? from);
}

public interface IQueueService
{
    Task<OpResult<WalkInDto>> CheckInAsync(string userId, CheckInDto input);
    Task<OpResult<List<WalkInDto>>> GetQueueAsync(string userId, bool isDoctor, DateOnly? date, int? doctorId, bool earlierOpen);
    Task<OpResult<WalkInDto>> CallNextAsync(string userId);
    Task<OpResult<WalkInDto>> MarkAbsentAsync(string userId, int walkInId, VersionedCommandDto input);
    Task<OpResult<WalkInDto>> RejoinAsync(int walkInId, VersionedCommandDto input);
    Task<OpResult<WalkInDto>> CancelAsync(string userId, int walkInId, CancelDto input);
    Task<OpResult<int>> CloseDayAsync(string userId, CloseDayDto input);
}

public interface IConsultationService
{
    Task<OpResult<ConsultationDto>> StartAsync(string userId, int walkInId);
    Task<OpResult<ConsultationDto>> GetAsync(string userId, int consultationId);
    Task<OpResult<List<HistoryItemDto>>> GetHistoryAsync(string userId, int consultationId);
    Task<OpResult<ConsultationDto>> SaveDraftAsync(string userId, int consultationId, ConsultationSaveDto input);
    Task<OpResult<CompleteResultDto>> CompleteAsync(string userId, int consultationId, byte[] rowVersion);
}

public interface IBillingService
{
    Task<OpResult<List<InvoiceSummaryDto>>> ListAsync(string? status);
    Task<OpResult<InvoiceDetailDto>> GetAsync(int invoiceId);
    Task<OpResult<InvoiceDetailDto>> PayAsync(string userId, int invoiceId, PayDto input);
}
