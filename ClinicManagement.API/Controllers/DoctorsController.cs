using ClinicManagement.Application.DTOs;
using ClinicManagement.Application.Interfaces.Services;
using ClinicManagement.Application.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ClinicManagement.API.Controllers;

[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[ApiController]
[Route("api/doctors")]
public class DoctorsController(IDoctorService service) : ControllerBase
{
    // Reception needs the list to choose a doctor at check-in.
    [Authorize(Roles = ClinicRoles.PatientEditors)]
    [HttpGet]
    public async Task<IActionResult> List([FromQuery] bool includeInactive = false)
        => this.ToAction(await service.ListAsync(includeInactive && User.IsInRole(ClinicRoles.Admin)));

    // Doctor-role accounts that do not have a doctor profile yet.
    [Authorize(Roles = ClinicRoles.Admin)]
    [HttpGet("staff-options")]
    public async Task<IActionResult> StaffOptions() => this.ToAction(await service.GetStaffOptionsAsync());

    [Authorize(Roles = ClinicRoles.Admin)]
    [HttpPost]
    public async Task<IActionResult> Create(DoctorCreateDto input) => this.ToAction(await service.CreateAsync(input));

    [Authorize(Roles = ClinicRoles.Admin)]
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, DoctorUpdateDto input) => this.ToAction(await service.UpdateAsync(id, input));
}

[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[ApiController]
[Route("api/doctor-schedules")]
public class DoctorSchedulesController(IDoctorService service) : ControllerBase
{
    // A doctor creates and edits only their own working hours (identity comes from the token).
    [Authorize(Roles = ClinicRoles.Doctor)]
    [HttpPost]
    public async Task<IActionResult> Create(ScheduleCreateDto input)
        => this.ToAction(await service.CreateScheduleAsync(this.CurrentUserId(), input));

    [Authorize(Roles = ClinicRoles.Doctor)]
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, ScheduleCreateDto input)
        => this.ToAction(await service.UpdateScheduleAsync(this.CurrentUserId(), id, input));

    // Staff can read; a doctor only ever receives their own.
    [Authorize(Roles = ClinicRoles.AllStaff)]
    [HttpGet]
    public async Task<IActionResult> List([FromQuery] int? doctorId, [FromQuery] DateOnly? from)
        => this.ToAction(await service.ListSchedulesAsync(this.CurrentUserId(), User.IsInRole(ClinicRoles.Doctor), doctorId, from));
}
