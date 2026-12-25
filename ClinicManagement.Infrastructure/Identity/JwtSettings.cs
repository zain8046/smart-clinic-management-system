namespace ClinicManagement.Infrastructure.Identity;
//JwtSettings is our own configuration class. It holds the settings required to generate JWT tokens.
public class JwtSettings
{
    public string Issuer { get; set; } = "SmartClinic.API";

    public string Audience { get; set; } = "SmartClinic.Web";

    public string Key { get; set; } = string.Empty;

    public int Minutes { get; set; } = 15;
}