using ClinicManagement.API.Security;
using ClinicManagement.Application.Common;
using ClinicManagement.Infrastructure.Identity;

using ClinicManagement.Application.Interfaces;
using ClinicManagement.Application.Services;
using ClinicManagement.Application.Interfaces.Repositories;
using ClinicManagement.Application.Interfaces.Services;
using ClinicManagement.Application.Mapping;
using ClinicManagement.Infrastructure.Persistence;
using ClinicManagement.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter()))
    .ConfigureApiBehaviorOptions(options =>
{
    options.InvalidModelStateResponseFactory = context =>
        new Microsoft.AspNetCore.Mvc.BadRequestObjectResult(
            ApiResponse<object>.CreateFailure("Please correct the input.",
                context.ModelState.Values.SelectMany(v => v.Errors)
                    .Select(e => string.IsNullOrWhiteSpace(e.ErrorMessage) ? "Invalid input value." : e.ErrorMessage).ToArray()));
});
builder.Services.AddOpenApi();

// Existing Clinic Info service
builder.Services.AddScoped<IClinicInfoService, ClinicInfoService>();

// Database registration
builder.Services.AddDbContext<ClinicDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection")));

// Repository registration
builder.Services.AddScoped<IPatientRepository, PatientRepository>();
builder.Services.AddScoped<IDoctorRepository, DoctorRepository>();
builder.Services.AddScoped<IQueueRepository, QueueRepository>();
builder.Services.AddScoped<IConsultationRepository, ConsultationRepository>();
builder.Services.AddScoped<IBillingRepository, BillingRepository>();
builder.Services.AddSingleton<IClinicClock, ClinicClock>();

// Service registration
builder.Services.AddScoped<IPatientService, PatientService>();
builder.Services.AddScoped<IDoctorService, DoctorService>();
builder.Services.AddScoped<IQueueService, QueueService>();
builder.Services.AddScoped<IConsultationService, ConsultationService>();
builder.Services.AddScoped<IBillingService, BillingService>();

// AutoMapper registration
builder.Services.AddAutoMapper(cfg => { }, typeof(PatientMappingProfile));

builder.Services.AddClinicAuthentication(builder.Configuration);

var app = builder.Build();
await IdentitySeed.RunAsync(app.Services, app.Environment.IsDevelopment() ? app.Configuration : null);

// Keep unexpected server details in logs, not in the response sent to clients.
app.UseExceptionHandler(handler => handler.Run(async context =>
{
    var error = context.Features.Get<Microsoft.AspNetCore.Diagnostics.IExceptionHandlerFeature>()?.Error;
    var conflict = error is DbUpdateConcurrencyException ||
        error?.InnerException is Microsoft.Data.SqlClient.SqlException { Number: 547 or 2601 or 2627 };
    context.Response.StatusCode = conflict ? StatusCodes.Status409Conflict : StatusCodes.Status500InternalServerError;
    await context.Response.WriteAsJsonAsync(ApiResponse<object>.CreateFailure(conflict ? "The record changed or is linked to other data. Refresh and try again." : "An unexpected server error occurred. Please try again later."));
}));

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}
app.UseHttpsRedirection();

app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.Run();
