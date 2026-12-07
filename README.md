# Smart Clinic Management System

The **Smart Clinic Management System** is designed to help a clinic manage patient information and day-to-day care in one organized system. It aims to replace scattered paper records with searchable patient histories and clearer workflows for appointments, walk-in visits, consultations, prescriptions, and billing.

> **Project status:** The repository currently contains an early .NET solution scaffold. The features below describe the planned system from the design document; they are not yet implemented. React has not been created in the project yet.

## Purpose

The system is intended to support patients, doctors, receptionists, and administrators while keeping access to sensitive clinical information limited by role. It will keep online appointments separate from the arrival-order walk-in queue, while giving doctors a view of both.

## Planned features

- Patient registration, search, and a permanent patient identifier
- Patient portal for permitted records and online appointment booking
- Doctor schedules and doctor-controlled online booking windows
- Separate online appointment and walk-in workflows
- Walk-in check-in with sequential queue tokens
- Consultation records, medical history, vital signs, diagnoses, and prescriptions
- Invoices, payment recording, and printable receipts
- Role-based access, audit history, and basic reports

These features follow the project design document and will be implemented over time.

## Main modules

| Module | Responsibility |
| --- | --- |
| Accounts and access | Sign-in, user roles, and permissions |
| Patients and doctors | Patient profiles, doctor profiles, and patient search |
| Scheduling | Doctor working hours, online booking windows, and appointments |
| Reception and walk-ins | Check-in, walk-in registration, and queue tokens |
| Clinical records | Consultations, medical history, vitals, diagnoses, and prescriptions |
| Billing | Invoices, payment records, and receipts |
| Administration | Clinic settings, staff management, audit review, and reports |

## Technology

The design document sets the following technical baseline:

- **Backend:** ASP.NET Core and C#
- **Database:** SQL Server
- **Data access:** Entity Framework Core
- **Architecture:** Clean Architecture
- **Frontend:** React is planned, but its project has not been created yet

The existing folder contains separate .NET projects for the API, Application, Domain, Infrastructure, and Web. The Web project is currently an ASP.NET Razor Pages scaffold; the implementation approach for the planned React frontend remains to be connected to the backend.

## Meet the Team

| Team member | GitHub profile |
| --- | --- |
| `Muhammad Zain Ul Abideen` | [![GitHub profile](https://img.shields.io/badge/GitHub-zain8046-181717?logo=github)](https://github.com/zain8046) |
| `Hafiz Abdul Ahad Khan` | [![GitHub profile](https://img.shields.io/badge/GitHub-HafizAbdulAhadKhan-181717?logo=github)](https://github.com/HafizAbdulAhadKhan) |
