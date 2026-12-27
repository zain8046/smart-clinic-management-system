using ClinicManagement.Application.Common;
using ClinicManagement.Application.DTOs;
using ClinicManagement.Application.Interfaces;
using ClinicManagement.Application.Interfaces.Repositories;
using ClinicManagement.Application.Security;
using ClinicManagement.Domain.Entities;
using ClinicManagement.Domain.Enums;
using ClinicManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ClinicManagement.Infrastructure.Repositories;

public class DoctorRepository(ClinicDbContext db, IClinicClock clock) : IDoctorRepository
{
    private static readonly WalkInStatus[] Unfinished =
        [WalkInStatus.Waiting, WalkInStatus.Called, WalkInStatus.InConsultation, WalkInStatus.Absent];

    public async Task<List<DoctorDto>> ListAsync(bool includeInactive)
    {
        var today = clock.Today;
        var now = clock.Now;
        // Doctors are joined to Identity users to get the display name.
        return await (from d in db.Doctors.AsNoTracking()
                      join u in db.Users on d.UserId equals u.Id
                      where includeInactive || d.IsActive
                      orderby u.FullName
                      select new DoctorDto
                      {
                          Id = d.Id,
                          UserId = d.UserId,
                          FullName = u.FullName,
                          Specialty = d.Specialty,
                          ConsultationFee = d.ConsultationFee,
                          IsActive = d.IsActive,
                          TodayStart = d.Schedules.Where(s => s.WorkDate == today).Select(s => (TimeOnly?)s.StartTime).FirstOrDefault(),
                          TodayEnd = d.Schedules.Where(s => s.WorkDate == today).Select(s => (TimeOnly?)s.EndTime).FirstOrDefault(),
                          CanCheckIn = d.IsActive && d.Schedules.Any(s => s.WorkDate == today && s.StartTime <= now && now < s.EndTime),
                          TodayWaiting = d.WalkIns.Count(w => w.VisitDate == today && w.Status == WalkInStatus.Waiting)
                      }).ToListAsync();
    }

    public async Task<List<StaffOptionDto>> GetUnlinkedDoctorAccountsAsync()
    {
        var doctorRoleId = await db.Roles.Where(r => r.Name == ClinicRoles.Doctor).Select(r => r.Id).FirstOrDefaultAsync();
        if (doctorRoleId is null) return new List<StaffOptionDto>();
        var linked = db.Doctors.Select(d => d.UserId);
        return await (from u in db.Users.AsNoTracking()
                      join ur in db.UserRoles on u.Id equals ur.UserId
                      where ur.RoleId == doctorRoleId && !linked.Contains(u.Id)
                      orderby u.FullName
                      select new StaffOptionDto { UserId = u.Id, FullName = u.FullName, Email = u.Email ?? "" }).ToListAsync();
    }

    public async Task<OpResult<DoctorDto>> CreateAsync(DoctorCreateDto input)
    {
        var user = await db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == input.UserId);
        if (user is null)
            return OpResult<DoctorDto>.Fail(Outcome.NotFound, "That staff account was not found.");

        var isDoctorAccount = await (from ur in db.UserRoles
                                     join r in db.Roles on ur.RoleId equals r.Id
                                     where ur.UserId == user.Id && r.Name == ClinicRoles.Doctor
                                     select ur).AnyAsync();
        if (!isDoctorAccount)
            return OpResult<DoctorDto>.Fail(Outcome.BadRequest, "Only an account with the Doctor role can have a doctor profile.");

        if (await db.Doctors.AnyAsync(d => d.UserId == user.Id))
            return OpResult<DoctorDto>.Fail(Outcome.Conflict, "That account already has a doctor profile.");

        var doctor = new Doctor
        {
            UserId = user.Id,
            Specialty = input.Specialty.Trim(),
            ConsultationFee = input.ConsultationFee,
            IsActive = true
        };
        db.Doctors.Add(doctor);
        try { await db.SaveChangesAsync(); }
        catch (DbUpdateException ex) when (DoctorTransaction.IsUniqueViolation(ex))
        {
            return OpResult<DoctorDto>.Fail(Outcome.Conflict, "That account already has a doctor profile.");
        }
        return OpResult<DoctorDto>.Created(ToDto(doctor, user.FullName), "Doctor profile created successfully.");
    }

    public Task<OpResult<DoctorDto>> UpdateAsync(int id, DoctorUpdateDto input) =>
        DoctorTransaction.RunAsync(db, id, async () =>
        {
            var doctor = await db.Doctors.FirstOrDefaultAsync(d => d.Id == id);
            if (doctor is null)
                return OpResult<DoctorDto>.Fail(Outcome.NotFound, "Doctor profile not found.");

            if (doctor.IsActive && !input.IsActive)
            {
                // Do not switch off a doctor who still has patients in the queue.
                var open = await db.WalkIns.CountAsync(w => w.DoctorId == id && Unfinished.Contains(w.Status));
                if (open > 0)
                    return OpResult<DoctorDto>.Fail(Outcome.Conflict,
                        $"This doctor still has {open} unfinished visit(s). Finish or cancel them on the Queue page before deactivating.");
            }

            doctor.Specialty = input.Specialty.Trim();
            doctor.ConsultationFee = input.ConsultationFee;   // old invoices keep their own saved amount
            doctor.IsActive = input.IsActive;
            await db.SaveChangesAsync();

            var name = await db.Users.Where(u => u.Id == doctor.UserId).Select(u => u.FullName).FirstAsync();
            return OpResult<DoctorDto>.Ok(ToDto(doctor, name), "Doctor profile updated successfully.");
        });

    public Task<int?> GetDoctorIdByUserIdAsync(string userId) =>
        db.Doctors.AsNoTracking().Where(d => d.UserId == userId).Select(d => (int?)d.Id).FirstOrDefaultAsync();

    public Task<OpResult<ScheduleDto>> CreateScheduleAsync(int doctorId, ScheduleCreateDto input) =>
        DoctorTransaction.RunAsync(db, doctorId, async () =>
        {
            var doctor = await db.Doctors.AsNoTracking().FirstOrDefaultAsync(d => d.Id == doctorId);
            if (doctor is null) return OpResult<ScheduleDto>.Fail(Outcome.NotFound, "Doctor profile not found.");
            if (!doctor.IsActive) return OpResult<ScheduleDto>.Fail(Outcome.BadRequest, "An inactive doctor cannot set working hours.");
            if (input.WorkDate < clock.Today)
                return OpResult<ScheduleDto>.Fail(Outcome.BadRequest, "Choose today or a future date.");
            if (await db.DoctorSchedules.AnyAsync(s => s.DoctorId == doctorId && s.WorkDate == input.WorkDate))
                return OpResult<ScheduleDto>.Fail(Outcome.Conflict, "You already have a working period for that date.");

            var schedule = new DoctorSchedule { DoctorId = doctorId, WorkDate = input.WorkDate, StartTime = input.StartTime, EndTime = input.EndTime };
            db.DoctorSchedules.Add(schedule);
            try { await db.SaveChangesAsync(); }
            catch (DbUpdateException ex) when (DoctorTransaction.IsUniqueViolation(ex))
            {
                return OpResult<ScheduleDto>.Fail(Outcome.Conflict, "You already have a working period for that date.");
            }
            return OpResult<ScheduleDto>.Created(await LoadScheduleAsync(schedule.Id), "Working period saved successfully.");
        });

    public Task<OpResult<ScheduleDto>> UpdateScheduleAsync(int doctorId, int scheduleId, ScheduleCreateDto input) =>
        DoctorTransaction.RunAsync(db, doctorId, async () =>
        {
            var schedule = await db.DoctorSchedules.FirstOrDefaultAsync(s => s.Id == scheduleId);
            if (schedule is null) return OpResult<ScheduleDto>.Fail(Outcome.NotFound, "Working period not found.");
            if (schedule.DoctorId != doctorId) return OpResult<ScheduleDto>.Fail(Outcome.Forbidden, "That working period belongs to another doctor.");
            if (schedule.WorkDate < clock.Today || !await db.Doctors.AnyAsync(d => d.Id == doctorId && d.IsActive))
                return OpResult<ScheduleDto>.Fail(Outcome.Conflict, "Only current or future hours for an active doctor can change.");
            // The date is fixed; only the hours can change, and only while nobody has arrived yet.
            if (input.WorkDate != schedule.WorkDate)
                return OpResult<ScheduleDto>.Fail(Outcome.BadRequest, "The date of a working period cannot be changed. Create a new period instead.");
            if (await db.WalkIns.AnyAsync(w => w.DoctorScheduleId == scheduleId))
                return OpResult<ScheduleDto>.Fail(Outcome.Conflict, "Patients have already checked in for this date, so the hours are locked.");

            schedule.StartTime = input.StartTime;
            schedule.EndTime = input.EndTime;
            await db.SaveChangesAsync();
            return OpResult<ScheduleDto>.Ok(await LoadScheduleAsync(schedule.Id), "Working period updated successfully.");
        });

    public async Task<List<ScheduleDto>> ListSchedulesAsync(int doctorId, DateOnly from) =>
        await ProjectSchedules(db.DoctorSchedules.AsNoTracking().Where(s => s.DoctorId == doctorId && s.WorkDate >= from))
            .OrderBy(s => s.WorkDate).ToListAsync();

    private async Task<ScheduleDto> LoadScheduleAsync(int id) =>
        await ProjectSchedules(db.DoctorSchedules.AsNoTracking().Where(s => s.Id == id)).FirstAsync();

    private IQueryable<ScheduleDto> ProjectSchedules(IQueryable<DoctorSchedule> q) =>
        q.Select(s => new ScheduleDto
        {
            Id = s.Id,
            DoctorId = s.DoctorId,
            DoctorName = db.Users.Where(u => u.Id == s.Doctor!.UserId).Select(u => u.FullName).FirstOrDefault() ?? "",
            WorkDate = s.WorkDate,
            StartTime = s.StartTime,
            EndTime = s.EndTime,
            HasVisits = db.WalkIns.Any(w => w.DoctorScheduleId == s.Id)
        });

    private static DoctorDto ToDto(Doctor d, string fullName) => new()
    {
        Id = d.Id, UserId = d.UserId, FullName = fullName, Specialty = d.Specialty,
        ConsultationFee = d.ConsultationFee, IsActive = d.IsActive
    };
}
