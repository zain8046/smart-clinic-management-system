using ClinicManagement.Application.DTOs;
using ClinicManagement.Application.Interfaces.Services;
using ClinicManagement.Application.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ClinicManagement.API.Controllers;

// Billing sees who, when and how much. Never diagnosis or medicines.
[Authorize(Roles = ClinicRoles.PatientEditors)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[ApiController]
[Route("api/invoices")]
public class InvoicesController(IBillingService service) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List([FromQuery] string? status) => this.ToAction(await service.ListAsync(status));

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Get(int id) => this.ToAction(await service.GetAsync(id));

    [HttpPost("{id:int}/pay")]
    public async Task<IActionResult> Pay(int id, PayDto input)
        => this.ToAction(await service.PayAsync(this.CurrentUserId(), id, input));
}
