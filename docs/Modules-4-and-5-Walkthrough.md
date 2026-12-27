# Modules 4 and 5: what we built and how it connects

Plain-language guide. Nothing here has been compiled or run yet (see "What is NOT verified").

## 1. What Modules 1-3 gave us (the base)
- **Module 1:** the Web project (website) talks to the API project (the brain) over HTTPS.
- **Module 2:** Patients: register, search, edit. The Patient is a *person* with an Id.
- **Module 3:** staff logins (Admin, Receptionist, Doctor). Login gives a token (JWT); the Web cookie keeps it and attaches it to every API call.

Modules 4 and 5 sit on top of this. They reuse the same layers:
`Domain` (what things are) -> `Application` (rules) -> `Infrastructure` (database) -> `API` (URLs) -> `Web` (pages).

## 2. The story we implemented (no appointments)
1. Admin creates a **Doctor profile** for a Doctor-role account (specialty, fee).
2. The doctor sets **working hours** for a date.
3. A patient walks in. Reception **checks them in** to a doctor: a **WalkIn** is created with a **token number**.
4. The doctor **calls next**, **starts the consultation**, writes notes and medicines, then **completes** it.
5. Completing creates an **Invoice**. Reception **records payment**. A **receipt** can be printed.

## 3. Step by step

### Step A. Domain: new tables as C# classes
Doctor, DoctorSchedule, WalkIn, Consultation, Prescription (one medicine line), Invoice, Payment, plus status lists (WalkInStatus etc).
- **Patient vs WalkIn:** the Patient is the person forever; a WalkIn is one arrival on one day. History stays correct because each visit is its own row.
- **Token vs QueueOrder:** token is the number on the slip and never changes. QueueOrder is the place in line. If an absent patient comes back they keep the token but get a new, later QueueOrder.

### Step B. Application: rules and shapes of data
- **DTOs** are the small objects sent over the API (for example reception's billing DTO has no diagnosis).
- **Services** hold rules ("a doctor only touches their own patients").
- **OpResult** lets a service say *what kind* of result it was (OK, not found, forbidden, conflict) so the API can pick the right HTTP code.
- **IClinicClock** gives "today" in the clinic's time zone.

### Step C. Infrastructure: the database work
- `ClinicWorkflowModel` describes tables, unique rules and limits to the database. Examples: one token number per doctor per day, one consultation per visit, one invoice per consultation, one payment per invoice.
- **Why unique rules:** even if two people click at the same moment, the database refuses duplicates.
- **DoctorTransaction:** every queue change runs inside a transaction that first *locks that doctor's row*. Two receptionists checking in at once therefore get tokens 5 and 6, never 5 and 5.
- **RowVersion:** every screen carries a version stamp of the record. If someone else changed it first, you get a 409 "refresh" message instead of silently overwriting.
- **Invoice copies the fee** at completion, so changing the doctor's fee later never alters old bills.
- **Zero fee:** the invoice is created already Paid, with no payment row ("No payment required").
- **Completing is all-or-nothing:** consultation done + visit done + invoice created happen together or not at all.

### Step D. API: the URLs
| Who | What | URL |
|---|---|---|
| Admin | doctors | `api/doctors` (+ `staff-options`) |
| Doctor | own hours | `api/doctor-schedules` |
| Reception/Admin | check in, rejoin, cancel, close day | `api/walk-ins`, `.../rejoin`, `.../cancel`, `api/queue/close-day` |
| Doctor | call next, absent | `api/queue/call-next`, `api/walk-ins/{id}/absent` |
| Doctor | consultation | `api/walk-ins/{id}/consultation`, `api/consultations/{id}` (+ `/history`, `/complete`) |
| Reception/Admin | billing | `api/invoices`, `api/invoices/{id}/pay` |

There is no "set any status" endpoint: only named actions, so impossible jumps cannot happen.
The doctor is always found from the **login token**, never from a number the browser sends.

### Step E. Web: the pages
- Admin: **Doctors** (list, add/edit).
- Doctor: **My hours**, **My queue**, **Consultation** (with earlier visits at the side), **Prescription** (print).
- Reception: **Check in**, **Queue**, **Token slip** (print).
- Reception: **Billing** (list, take payment, receipt print).
Menu items change by role. Doctors land on *My queue* after login. Every button is a POST form with anti-forgery.

## 4. What to do now (in Visual Studio)
1. Copy the changed files over your solution (same folder structure).
2. Build. Send me any red errors.
3. Package Manager Console (Default project: Infrastructure, Startup: API):
   `Add-Migration AddClinicWorkflow -Project ClinicManagement.Infrastructure -StartupProject ClinicManagement.API -Context ClinicDbContext -OutputDir Persistence/Migrations`
   Open the generated file and check `Up` only creates new tables (nothing dropped from Patients/Identity). Then:
   `Update-Database -Project ClinicManagement.Infrastructure -StartupProject ClinicManagement.API -Context ClinicDbContext`
4. Run API and Web. As Admin: create a Doctor staff account, then Doctors > Add profile. As that Doctor: My hours > add today. As Reception: Check in. As Doctor: call next, start, complete. As Reception: Billing.

## 5. What is NOT verified
- No compile, migration or run was possible here. A separate read-through found no compile errors and two runtime bugs (fixed).
- The PDF's test scenarios (two receptionists at once, double payment, stale screen) still need to be run by you.
- Deviation: the PDF names two migrations; because tables reference each other we use one, `AddClinicWorkflow`.
- Extras beyond the PDF: `close-day` endpoint and editing working hours.
- The README is out of date.
