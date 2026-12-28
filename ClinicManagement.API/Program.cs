using ClinicManagement.API.Security;
using ClinicManagement.Application;
using ClinicManagement.Application.Common;
using ClinicManagement.Infrastructure;
using ClinicManagement.Infrastructure.Identity;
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

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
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
