using ClinicManagement.Application.DTOs;
using ClinicManagement.Application.Interfaces.Services;
using ClinicManagement.Application.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ClinicManagement.API.Controllers;

[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[ApiController]
public class QueueController(IQueueService service) : ControllerBase
{
    // ---- reception: arrivals ----

    [Authorize(Roles = ClinicRoles.PatientEditors)]
    [HttpPost("api/walk-ins")]
    public async Task<IActionResult> CheckIn(CheckInDto input)
        => this.ToAction(await service.CheckInAsync(this.CurrentUserId(), input));

    [Authorize(Roles = ClinicRoles.PatientEditors)]
    [HttpPost("api/walk-ins/{id:int}/rejoin")]
    public async Task<IActionResult> Rejoin(int id, VersionedCommandDto input)
        => this.ToAction(await service.RejoinAsync(id, input));

    [Authorize(Roles = ClinicRoles.PatientEditors)]
    [HttpPost("api/walk-ins/{id:int}/cancel")]
    public async Task<IActionResult> Cancel(int id, CancelDto input)
        => this.ToAction(await service.CancelAsync(this.CurrentUserId(), id, input));

    [Authorize(Roles = ClinicRoles.PatientEditors)]
    [HttpPost("api/queue/close-day")]
    public async Task<IActionResult> CloseDay(CloseDayDto input)
        => this.ToAction(await service.CloseDayAsync(this.CurrentUserId(), input));

    // ---- doctor: the named state commands (there is deliberately no "set status" endpoint) ----

    [Authorize(Roles = ClinicRoles.Doctor)]
    [HttpPost("api/queue/call-next")]
    public async Task<IActionResult> CallNext()
        => this.ToAction(await service.CallNextAsync(this.CurrentUserId()));

    [Authorize(Roles = ClinicRoles.Doctor)]
    [HttpPost("api/walk-ins/{id:int}/absent")]
    public async Task<IActionResult> Absent(int id, VersionedCommandDto input)
        => this.ToAction(await service.MarkAbsentAsync(this.CurrentUserId(), id, input));

    // ---- read ----

    [Authorize(Roles = ClinicRoles.AllStaff)]
    [HttpGet("api/queue")]
    public async Task<IActionResult> Get([FromQuery] DateOnly? date, [FromQuery] int? doctorId, [FromQuery] bool earlierOpen = false)
        => this.ToAction(await service.GetQueueAsync(this.CurrentUserId(), User.IsInRole(ClinicRoles.Doctor), date, doctorId, earlierOpen));
}
