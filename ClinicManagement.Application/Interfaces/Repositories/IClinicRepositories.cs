using ClinicManagement.Application.Common;
using ClinicManagement.Application.DTOs;

namespace ClinicManagement.Application.Interfaces.Repositories;

// These contracts are implemented in Infrastructure. Every method that changes several rows does so
// inside ONE database transaction, which is why they are written per feature and not as generic CRUD.

public interface IDoctorRepository
{
    Task<List<DoctorDto>> ListAsync(bool includeInactive);
    Task<List<StaffOptionDto>> GetUnlinkedDoctorAccountsAsync();
    Task<OpResult<DoctorDto>> CreateAsync(DoctorCreateDto input);
    Task<OpResult<DoctorDto>> UpdateAsync(int id, DoctorUpdateDto input);
    Task<int?> GetDoctorIdByUserIdAsync(string userId);
    Task<OpResult<ScheduleDto>> CreateScheduleAsync(int doctorId, ScheduleCreateDto input);
    Task<OpResult<ScheduleDto>> UpdateScheduleAsync(int doctorId, int scheduleId, ScheduleCreateDto input);
    Task<List<ScheduleDto>> ListSchedulesAsync(int doctorId, DateOnly from);
}

public interface IQueueRepository
{
    Task<OpResult<WalkInDto>> CheckInAsync(int patientId, int doctorId, string userId);
    Task<List<WalkInDto>> GetQueueAsync(DateOnly date, int? doctorId, bool earlierOpen);
    Task<OpResult<WalkInDto>> CallNextAsync(int doctorId);
    Task<OpResult<WalkInDto>> MarkAbsentAsync(int doctorId, int walkInId, byte[] rowVersion);
    Task<OpResult<WalkInDto>> RejoinAsync(int walkInId, byte[] rowVersion);
    Task<OpResult<WalkInDto>> CancelAsync(int walkInId, string userId, string reason, byte[] rowVersion);
    Task<OpResult<int>> CloseDayAsync(int doctorId, string userId, DateOnly visitDate);
}

public interface IConsultationRepository
{
    Task<OpResult<ConsultationDto>> StartAsync(int doctorId, int walkInId);
    Task<OpResult<ConsultationDto>> GetAsync(int doctorId, int consultationId);
    Task<OpResult<List<HistoryItemDto>>> GetHistoryAsync(int doctorId, int consultationId);
    Task<OpResult<ConsultationDto>> SaveDraftAsync(int doctorId, int consultationId, ConsultationSaveDto input);
    Task<OpResult<CompleteResultDto>> CompleteAsync(int doctorId, int consultationId, byte[] rowVersion);
}

public interface IBillingRepository
{
    Task<List<InvoiceSummaryDto>> ListAsync(string? status);
    Task<OpResult<InvoiceDetailDto>> GetAsync(int invoiceId);
    Task<OpResult<InvoiceDetailDto>> PayAsync(int invoiceId, string userId, PayDto input);
}
