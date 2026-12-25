using ClinicManagement.Web.Services;
using Microsoft.AspNetCore.Authentication.Cookies;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddAntiforgery(options => options.Cookie.SecurePolicy = CookieSecurePolicy.Always);
builder.Services.AddRazorPages(options =>
{
    options.Conventions.AuthorizeFolder("/Patients");
    options.Conventions.AuthorizePage("/Patients/Edit", "PatientEditors");
    options.Conventions.AuthorizeFolder("/Admin", "AdminOnly");
    options.Conventions.AuthorizePage("/Account/ChangePassword");
    options.Conventions.AuthorizePage("/Account/Logout");
}).AddMvcOptions(options => options.Filters.Add(new Microsoft.AspNetCore.Mvc.ResponseCacheAttribute
{
    NoStore = true,
    Location = Microsoft.AspNetCore.Mvc.ResponseCacheLocation.None
}));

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
    options.AddPolicy("PatientEditors", policy => policy.RequireRole("Admin", "Receptionist"));
});
builder.Services.AddHttpContextAccessor();
builder.Services.AddTransient<BearerTokenHandler>();
builder.Services.AddScoped<PatientApiClient>();
builder.Services.AddHttpClient("ClinicApi", client =>
{
    client.BaseAddress = new Uri("https://localhost:7232/");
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
