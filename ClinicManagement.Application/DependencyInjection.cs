using ClinicManagement.Application.Interfaces;
using ClinicManagement.Application.Interfaces.Services;
using ClinicManagement.Application.Mapping;
using ClinicManagement.Application.Services;
using Microsoft.Extensions.DependencyInjection;

namespace ClinicManagement.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<IClinicInfoService, ClinicInfoService>();
        services.AddScoped<IPatientService, PatientService>();
        services.AddScoped<IDoctorService, DoctorService>();
        services.AddScoped<IQueueService, QueueService>();
        services.AddScoped<IConsultationService, ConsultationService>();
        services.AddScoped<IBillingService, BillingService>();

        services.AddAutoMapper(cfg => { }, typeof(PatientMappingProfile));

        return services;
    }
}
