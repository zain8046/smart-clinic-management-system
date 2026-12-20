# Module 2: patient records

The existing Module 1 clinic connection remains available on the home page.
Open **Patients** in the navigation to use the new workflow.

## Run the application

From `D:\smart-clinic-management-system`, open two terminals:

```powershell
dotnet run --project ClinicManagement.API --launch-profile http
```

```powershell
dotnet run --project ClinicManagement.Web --launch-profile http
```

Open `http://localhost:5058/Patients`. The API listens on port 5028.
The existing connection still points to `SmartClinic` on `(localdb)\MSSQLLocalDB`.
No schema change or additional migration is required by this completion work.

## What was completed

- Replaced the MVC controller placeholder with the patient API routes.
- Added input validation and structured validation errors.
- Added search by patient ID, name or phone in the patient-specific repository.
- Added Razor list/search, create/edit and details pages, including confirmed deletion.
- Preserved optional email, birth date, gender and address fields.
- Added API exception handling that returns a safe message while server diagnostics remain logged.
- Added a Web HTTP helper that handles API errors, invalid responses and timeouts.

## Follow a request

`Browser → Razor PageModel → PatientApiClient → PatientsController → PatientService → PatientRepository → ClinicDbContext → SQL Server`

The response comes back as JSON containing `success`, `message`, `data` and `errors`.
Web has its own JSON models and does not reference the backend projects or query SQL.
The original clinic-info endpoint keeps its original contract.

## Decisions to understand

**Preserve the existing service design.** The service already returns `ApiResponse<T>`
and controls when `SaveChangesAsync` commits. That behavior remains in place.
The controller turns successful or missing results into HTTP responses.

**Search belongs to the patient repository.** Name and phone are patient-specific
fields. Filtering happens in SQL through LINQ; read-only search uses `AsNoTracking`.
This first version returns the matching list without pagination and is intended for
a small learning dataset.

**Validate both entry points.** Web validation supplies form feedback. API validation
protects requests sent without the form. Required name/phone and maximum lengths
match the existing schema. Optional email is format-checked; a supplied birth date
must fall between 1900-01-01 and the server's current local date.

**Preserve identity.** The mapper ignores Id and CreatedAtUtc when applying editable
input. An address change must not create a new identity or overwrite creation time.
Names and phone numbers are not unique person identifiers; search before registering.

**Separate failures from empty lists.** A successful search with no matches displays
“No matching patients.” An unreachable API displays an error instead.

**Deletion is deliberate.** The browser requires confirmation and uses Razor's
anti-forgery protection. The API DELETE route itself performs the requested deletion;
the checkbox is a usability safeguard, not authorization. Before linked visits are
introduced, retain/restrict deletion of records with clinical history. No optimistic
concurrency token is introduced in this module, so simultaneous profile edits remain
last-write-wins.

## API outcomes

| Request | Successful outcome |
| --- | --- |
| GET `/api/patients?term=...` | 200 with matching patients |
| GET `/api/patients/{id}` | 200 with one patient |
| POST `/api/patients` | 201 with the new patient and Location header |
| PUT `/api/patients/{id}` | 200 with updated patient |
| DELETE `/api/patients/{id}` | 200 with deletion confirmation |

Invalid input returns 400. A nonexistent patient returns 404. Relevant database
constraint/concurrency failures return 409; unexpected exceptions return a safe 500
response. Login and role authorization are still Module 3, so use fictional local
data at this stage rather than treating this as a deployed clinical system.

## Verification completed

The solution builds with zero warnings and zero errors. After the frontend was
complete, 29 HTTP/database checks passed using a separate LocalDB instance and
`SmartClinicCompletionVerification` database, created from the existing migration.
The original SmartClinic database was not modified by these tests.

Checks covered API CRUD, 201/400/404 responses, search, input trimming, invalid names,
dates and email, optional fields, Razor form submissions with anti-forgery tokens,
deletion confirmation, preserved IDs/timestamps, restart persistence, API outage
and recovery, and Module 1 compatibility. These checks exercise rendered HTML and
HTTP behavior; they are not a visual browser-layout review.

## Practise explaining

1. Why must the API validate a request even if the form validates it?
2. Why does updating a patient preserve the ID and creation time?
3. Which layer performs SQL queries, and which layer decides when to save?
4. Why can the Web app show an error while the API is stopped?
5. Why is confirming deletion different from being authorized to delete?
