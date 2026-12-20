
using ClinicManagement.Application.Interfaces;
using ClinicManagement.Application.Services;
using ClinicManagement.Application.Interfaces.Repositories;
using ClinicManagement.Application.Interfaces.Services;
using ClinicManagement.Application.Mapping;
using ClinicManagement.Infrastructure.Persistence;
using ClinicManagement.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers().ConfigureApiBehaviorOptions(options =>
{
    options.InvalidModelStateResponseFactory = context =>
        new Microsoft.AspNetCore.Mvc.BadRequestObjectResult(
            new ClinicManagement.Application.Common.ApiResponse<object>
            {
                Success = false,
                Message = "Please correct the input.",
                Errors = context.ModelState.Values.SelectMany(v => v.Errors)
                    .Select(e => string.IsNullOrWhiteSpace(e.ErrorMessage) ? "Invalid input value." : e.ErrorMessage).ToArray()
            });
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

// Service registration
builder.Services.AddScoped<IPatientService, PatientService>();

// AutoMapper registration
builder.Services.AddAutoMapper(cfg => { }, typeof(PatientMappingProfile));

var app = builder.Build();

// Keep unexpected server details in logs, not in the response sent to clients.
app.UseExceptionHandler(handler => handler.Run(async context =>
{
    var error = context.Features.Get<Microsoft.AspNetCore.Diagnostics.IExceptionHandlerFeature>()?.Error;
    var conflict = error is DbUpdateConcurrencyException ||
        error?.InnerException is Microsoft.Data.SqlClient.SqlException { Number: 547 or 2601 or 2627 };
    context.Response.StatusCode = conflict ? StatusCodes.Status409Conflict : StatusCodes.Status500InternalServerError;
    await context.Response.WriteAsJsonAsync(new ClinicManagement.Application.Common.ApiResponse<object>
    {
        Success = false,
        Message = conflict ? "The record changed or is linked to other data. Refresh and try again." : "An unexpected server error occurred. Please try again later."
    });
}));

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}
else
{
    app.UseHttpsRedirection();
}

app.UseAuthorization();
app.MapControllers();
app.Run();
