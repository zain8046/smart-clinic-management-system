using AutoMapper;
using ClinicManagement.Application.DTOs;
using ClinicManagement.Domain.Entities;

namespace ClinicManagement.Application.Mapping;

public class PatientMappingProfile : Profile
{
    public PatientMappingProfile()
    {
        CreateMap<Patient, PatientDto>();

        CreateMap<PatientSaveDto, Patient>()
            .ForMember(p => p.Id, o => o.Ignore())
            .ForMember(p => p.CreatedAtUtc, o => o.Ignore())
            .ForMember(p => p.FullName,
                o => o.MapFrom(s => s.FullName.Trim()))
            .ForMember(p => p.Phone,
                o => o.MapFrom(s => s.Phone.Trim()));
    }
}
