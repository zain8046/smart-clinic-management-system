namespace ClinicManagement.Application.Security;

public static class ClinicRoles
{
    public const string Admin = "Admin";
    public const string Receptionist = "Receptionist";
    public const string Doctor = "Doctor";

    // Role group containing all staff members.
    // Any one of these roles can access endpoints protected by AllStaff.
    public const string AllStaff = "Admin,Receptionist,Doctor";
    // Only Admin and Receptionist can create or edit patient profiles.
    // Doctors are excluded because they have view-only permissions.
    public const string PatientEditors = "Admin,Receptionist";

    // Array containing all available roles.
    // Useful when creating roles in the database or validating role names.
    public static readonly string[] All =
    [
        Admin,
        Receptionist,
        Doctor
    ];
}