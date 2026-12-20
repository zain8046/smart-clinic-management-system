using ClinicManagement.Application.DTOs;
using ClinicManagement.Application.Interfaces.Services;
using Microsoft.AspNetCore.Mvc;

namespace ClinicManagement.API.Controllers;

[ApiController]
[Route("api/patients")]
public class PatientsController : ControllerBase
{
    private readonly IPatientService _service;
    public PatientsController(IPatientService service) { _service = service; }

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] string? term)
        => Ok(await _service.GetAllPatientsAsync(term));

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var result = await _service.GetPatientByIdAsync(id);
        return result.Success ? Ok(result) : NotFound(result);
    }

    [HttpPost]
    public async Task<IActionResult> Create(PatientSaveDto input)
    {
        var result = await _service.CreatePatientAsync(input);
        return CreatedAtAction(nameof(GetById), new { id = result.Data!.Id }, result);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, PatientSaveDto input)
    {
        var result = await _service.UpdatePatientAsync(id, input);
        return result.Success ? Ok(result) : NotFound(result);
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await _service.DeletePatientAsync(id);
        return result.Success ? Ok(result) : NotFound(result);
    }
}
