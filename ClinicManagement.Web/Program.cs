using ClinicManagement.Web.Services;
using Microsoft.AspNetCore.Authentication.Cookies;

var builder = WebApplication.CreateBuilder(args);
if (builder.Configuration["Clinic:TimeZoneId"] is string zone)
    ClinicManagement.Web.Models.Fmt.Zone = TimeZoneInfo.FindSystemTimeZoneById(zone);
builder.Services.AddAntiforgery(options => options.Cookie.SecurePolicy = CookieSecurePolicy.Always);
builder.Services.AddRazorPages(options =>
{
    options.Conventions.AuthorizeFolder("/Patients");
    options.Conventions.AuthorizePage("/Patients/Edit", "PatientEditors");
    // Modules 4 and 5. Each page names its own role, because /Doctors holds both Admin pages and a Doctor page.
    options.Conventions.AuthorizePage("/Doctors/Index", "AdminOnly");
    options.Conventions.AuthorizePage("/Doctors/Edit", "AdminOnly");
    options.Conventions.AuthorizePage("/Doctors/Availability", "DoctorOnly");
    options.Conventions.AuthorizeFolder("/Reception", "PatientEditors");
    options.Conventions.AuthorizeFolder("/Billing", "PatientEditors");
    options.Conventions.AuthorizeFolder("/Doctor", "DoctorOnly");
    options.Conventions.AuthorizeFolder("/Admin", "AdminOnly");
    options.Conventions.AuthorizePage("/Account/ChangePassword");
    options.Conventions.AuthorizePage("/Account/Logout");
}).AddMvcOptions(options =>
{
    // Blank medicine rows and the edit-doctor form post empty text. Otherwise .NET would treat
    // every non-nullable string in the view models as "required".
    options.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true;
    options.Filters.Add(new Microsoft.AspNetCore.Mvc.ResponseCacheAttribute
    {
        NoStore = true,
        Location = Microsoft.AspNetCore.Mvc.ResponseCacheLocation.None
    });
});

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.Name = "SmartClinic.Staff";
        options.Cookie.HttpOnly = true;
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.LoginPath = "/Account/Login";
        options.AccessDeniedPath = "/Account/AccessDenied";
        options.SlidingExpiration = false;
    });
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("AdminOnly", policy => policy.RequireRole("Admin"));
    options.AddPolicy("DoctorOnly", policy => policy.RequireRole("Doctor"));
    options.AddPolicy("PatientEditors", policy => policy.RequireRole("Admin", "Receptionist"));
});
builder.Services.AddHttpContextAccessor();
builder.Services.AddTransient<BearerTokenHandler>();
builder.Services.AddScoped<PatientApiClient>();
builder.Services.AddHttpClient("ClinicApi", client =>
{
    client.BaseAddress = new Uri(builder.Configuration["Clinic:ApiUrl"] ?? "https://localhost:7232/");
    client.Timeout = TimeSpan.FromSeconds(5);
}).AddHttpMessageHandler<BearerTokenHandler>();
var app = builder.Build();
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}
app.UseHttpsRedirection();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.MapStaticAssets();
app.MapRazorPages().WithStaticAssets();
app.Run();
