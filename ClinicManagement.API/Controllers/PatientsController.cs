using Microsoft.AspNetCore.Authorization;
using ClinicManagement.Application.Security;
using ClinicManagement.Application.DTOs;
using ClinicManagement.Application.Interfaces.Services;
using Microsoft.AspNetCore.Mvc;

namespace ClinicManagement.API.Controllers;

[Authorize(Roles = ClinicRoles.AllStaff)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[ApiController]
[Route("api/patients")]
public class PatientsController : ControllerBase
{
    private readonly IPatientService _service;
    public PatientsController(IPatientService service) { _service = service; }

    // Derive access from the validated JWT. A doctor cannot request another doctor's directory.
    private string? TreatingUserId => User.IsInRole(ClinicRoles.Doctor) ? this.CurrentUserId() : null;

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] string? term)
        => Ok(await _service.GetAllPatientsAsync(term, TreatingUserId));

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var result = await _service.GetPatientByIdAsync(id, TreatingUserId);
        return result.Success ? Ok(result) : NotFound(result);
    }

    [Authorize(Roles = ClinicRoles.PatientEditors)]
    [HttpPost]
    public async Task<IActionResult> Create(PatientSaveDto input)
    {
        var result = await _service.CreatePatientAsync(input);
        return CreatedAtAction(nameof(GetById), new { id = result.Data!.Id }, result);
    }

    [Authorize(Roles = ClinicRoles.PatientEditors)]
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, PatientSaveDto input)
    {
        var result = await _service.UpdatePatientAsync(id, input);
        return result.Success ? Ok(result) : NotFound(result);
    }

    [Authorize(Roles = ClinicRoles.Admin)]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        return this.ToAction(await _service.DeletePatientAsync(id));
    }
}
