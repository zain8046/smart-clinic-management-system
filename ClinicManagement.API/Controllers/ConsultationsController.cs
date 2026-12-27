using ClinicManagement.Application.DTOs;
using ClinicManagement.Application.Interfaces.Services;
using ClinicManagement.Application.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ClinicManagement.API.Controllers;

// Medical data. Doctors only, and each doctor only reaches their own consultations.
[Authorize(Roles = ClinicRoles.Doctor)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[ApiController]
public class ConsultationsController(IConsultationService service) : ControllerBase
{
    [HttpPost("api/walk-ins/{walkInId:int}/consultation")]
    public async Task<IActionResult> Start(int walkInId)
        => this.ToAction(await service.StartAsync(this.CurrentUserId(), walkInId));

    [HttpGet("api/consultations/{id:int}")]
    public async Task<IActionResult> Get(int id)
        => this.ToAction(await service.GetAsync(this.CurrentUserId(), id));

    [HttpGet("api/consultations/{id:int}/history")]
    public async Task<IActionResult> History(int id)
        => this.ToAction(await service.GetHistoryAsync(this.CurrentUserId(), id));

    [HttpPut("api/consultations/{id:int}")]
    public async Task<IActionResult> Save(int id, ConsultationSaveDto input)
        => this.ToAction(await service.SaveDraftAsync(this.CurrentUserId(), id, input));

    [HttpPost("api/consultations/{id:int}/complete")]
    public async Task<IActionResult> Complete(int id, VersionedCommandDto input)
        => this.ToAction(await service.CompleteAsync(this.CurrentUserId(), id, input.RowVersion));
}
