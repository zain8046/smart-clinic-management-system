using ClinicManagement.Application.DTOs;
using ClinicManagement.Application.Interfaces;
using ClinicManagement.Domain.Entities;

namespace ClinicManagement.Application.Services;

public class ClinicInfoService : IClinicInfoService
{
    public ClinicInfoDto GetInfo()
    {
        var clinic = new ClinicProfile
        {
            Name = "Smart Clinic",
            VisitType = "Walk-in visits"
        };

        return new ClinicInfoDto
        {
            Name = clinic.Name,
            VisitType = clinic.VisitType,
            Message = "Clinic service connected."
        };
    }
}
