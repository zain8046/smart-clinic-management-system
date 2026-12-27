# Smart Clinic Management System

Smart Clinic is a staff-operated walk-in clinic application. Reception registers patients and assigns a daily token. Doctors call patients in arrival order, review earlier visits and save consultations. Completing a visit creates an invoice for reception. Payments are recorded manually. There is no public booking portal or payment processor.

## Run locally

1. Open `ClinicManagement.slnx` in Visual Studio with the .NET 10 SDK, ASP.NET web workload, SQL Server LocalDB and a trusted HTTPS development certificate.
2. Check the API connection to `SmartClinic` on `(localdb)\MSSQLLocalDB`. In **Manage User Secrets** for the API, keep the existing JWT settings. On a fresh machine set `Jwt:Key` to Base64 for at least 32 random bytes, and `Jwt:Minutes` between 1 and 60. For a fresh development database only, provide `BootstrapAdmin:Email` and `BootstrapAdmin:Password`. Choose a strong password with at least ten characters, mixed case, a digit and a symbol.
3. Build the solution. For a new or older database, review pending migrations. In Package Manager Console run `Update-Database -Project ClinicManagement.Infrastructure -StartupProject ClinicManagement.API -Context ClinicDbContext`. The repository includes InitialPatients, AddStaffIdentity and AddClinicWorkflow. Do not regenerate them or reset the database.
4. Configure both API and Web as startup projects, choose **https** and use **Debug > Start Without Debugging**. Open [Smart Clinic](https://localhost:7075). The [clinic information endpoint](https://localhost:7232/api/clinic-info) checks API connectivity.
5. After the first development Admin login, change the password, verify login and remove only the BootstrapAdmin settings. Keep the JWT configuration. Existing accounts are never reset by startup.

The default clinic time zone is Pakistan time and the Web displays fees in PKR. If overriding `Clinic:TimeZoneId`, set the same supported zone in both applications. Web uses `Clinic:ApiUrl` if configured, otherwise the default HTTPS API address.

## Demonstrate the clinic

| Staff | What to do |
| --- | --- |
| Admin | Create staff, then link a Doctor account to a specialty and consultation fee on **Doctors**. |
| Doctor | Set one dated work period in **My hours**. Arrivals open at the start and stop at the end. |
| Receptionist or Admin | Find or register a fictional patient. Check in with an available doctor and print the token. |
| Doctor | Open **My queue**, call next and start. Save a draft with complaint, diagnosis and optional medicines. Complete and bill, then print the prescription. |
| Receptionist or Admin | Open **Billing**, verify the invoice, record the full payment and print the receipt. A zero fee requires no payment. |

Use separate browser profiles for simultaneous staff sessions. Refresh queue pages after another staff member makes changes. Open the account menu to change a password or sign out.

## Architecture

The Razor Pages Web client uses a protected cookie and calls the API over HTTPS. The API validates the JWT, roles and request data. Application services coordinate permissions and use cases. Infrastructure handles Identity, EF Core and transactional writes. Domain contains clinic entities and status definitions.

See [the workflow walkthrough](docs/Modules-4-and-5-Walkthrough.md) for queue rules, concurrency and verification steps.

## Meet the Team

| Team member | GitHub profile |
| --- | --- |
| `Muhammad Zain Ul Abideen` | [![GitHub profile](https://img.shields.io/badge/GitHub-zain8046-181717?logo=github)](https://github.com/zain8046) |
| `Hafiz Abdul Ahad Khan` | [![GitHub profile](https://img.shields.io/badge/GitHub-HafizAbdulAhadKhan-181717?logo=github)](https://github.com/HafizAbdulAhadKhan) |
