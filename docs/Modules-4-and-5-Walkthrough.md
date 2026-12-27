# Modules 4 and 5: what we built and how it connects

Use this alongside the [setup and demo instructions](../README.md).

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
- **RowVersion:** draft, payment and individual queue updates carry a version stamp. If someone else changed it first, you get a 409 "refresh" message instead of silently overwriting.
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
Menu items change by role. Doctors land on *My queue* after login. Razor forms use anti-forgery tokens for changes.

## 4. Rules to demonstrate

- The queue resets per doctor and clinic date. A returning absent patient retains the original token and moves to the end. Rejoin is allowed only on the same day before closing.
- After the working period, previously checked-in patients may finish. For one doctor, the close-day command requires the current visit date and rejects an active call or consultation. The confirmation cancels remaining waiting and absent visits. Open earlier dates to finish a draft or resolve old visits explicitly.
- The API derives doctor ownership from the signed-in account. History includes encounters completed before the current one began. Reception sees financial details without clinical text.
- The Web saves a draft and sends the returned row version to the completion endpoint. A concurrent edit produces a conflict. Review and refresh before retrying. The completed clinical record becomes read-only.
- Payment requires the invoice version, method and exact fee. Manual electronic means the payment was received through another channel. A receipt uses the payment reference and includes the invoice reference separately.

## 5. Repeatable acceptance checks

Use fictional records in a separate development database. Confirm database contents after each operation.

| Exercise | Expected result |
| --- | --- |
| Two concurrent arrivals and two concurrent calls | Distinct tokens and only one active call for the doctor. |
| Change hours or deactivate after arrival | Conflict while the queue is active. |
| Cancel a waiting visit, then call another | Cancelled visit never selected and token never reused. |
| Try a second doctor’s consultation and a receptionist’s clinical request | Access denied. |
| Save in two tabs and complete with the stale version | Conflict with the latest draft preserved. |
| Complete twice or submit two payments | One invoice and at most one payment for that invoice. |
| Change fee after completion | Existing invoice stays at its original amount. |
| Register another visit for the same patient | Earlier completed encounter appears in history. |
| Delete a linked patient | Request rejected with the history preserved. |
| Close a historical date or close before working hours end | Conflict, with today’s queue unaffected. |
| Reload after restarting both hosts | Stored visits and financial records remain available. |
