using ClinicManagement.Application.DTOs;
using ClinicManagement.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace ClinicManagement.API.Controllers;

[ApiController]
[Route("api/clinic-info")]
public class ClinicInfoController : ControllerBase
{
    private readonly IClinicInfoService _clinicInfoService;

    public ClinicInfoController(IClinicInfoService clinicInfoService)
    {
        _clinicInfoService = clinicInfoService;
    }

    [HttpGet]
    public ActionResult<ClinicInfoDto> Get()
    {
        var result = _clinicInfoService.GetInfo();
        return Ok(result);
    }
}
