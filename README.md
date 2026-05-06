# PeopleCore HRMS

A full-stack **Human Resource Management System** built on a microservices architecture. PeopleCore covers the complete employee lifecycle — from recruitment and onboarding through payroll, attendance, leave management, and offboarding.

---

## Table of Contents

- [Architecture Overview](#architecture-overview)
- [Tech Stack](#tech-stack)
- [Services](#services)
- [Frontend](#frontend)
- [Roles & Permissions](#roles--permissions)
- [Getting Started](#getting-started)
- [Default Credentials](#default-credentials)
- [API Gateway](#api-gateway)
- [Database](#database)
- [Messaging](#messaging)
- [Payroll Workflow](#payroll-workflow)
- [Leave Approval Rules](#leave-approval-rules)
- [Candidate-to-Employee Flow](#candidate-to-employee-flow)
- [Project Structure](#project-structure)
- [Environment Variables](#environment-variables)
- [Known Limitations](#known-limitations)

---

## Architecture Overview

```
┌─────────────────────────────────────────────────────────┐
│              Angular 21 Frontend  :4200                 │
└────────────────────────┬────────────────────────────────┘
                         │ HTTP
              ┌──────────▼──────────┐
              │   Ocelot API Gateway │  :5053
              │   JWT enforcement    │
              │   Swagger aggregation│
              └──────────┬──────────┘
       ┌──────────┬──────┴──────┬──────────┬──────────┐
       ▼          ▼             ▼          ▼          ▼
  Identity    Employee      Workforce   Payroll    Talent
   :5001       :5100          :5003      :5088      :5112
       │          │             │          │          │
       └──────────┴─────────────┴──────────┴──────────┘
                         │                    │
                  SQL Server :1433      RabbitMQ :5672
```

All services share a single SQL Server instance but use **separate databases** (database-per-service pattern). Async cross-service communication goes through **RabbitMQ via MassTransit**.

---

## Tech Stack

### Backend
| Layer | Technology |
|---|---|
| Runtime | .NET 10 / ASP.NET Core 10 |
| ORM | Entity Framework Core 9 |
| CQRS | MediatR |
| Messaging | MassTransit + RabbitMQ |
| API Gateway | Ocelot |
| Auth | JWT (RSA-2048) + ASP.NET Identity |
| Password Hashing | BCrypt (work factor 12) |
| Logging | Serilog |
| Database | SQL Server 2022 |

### Frontend
| Layer | Technology |
|---|---|
| Framework | Angular 21 |
| Language | TypeScript 5.9 |
| UI | Angular Material |
| Reactive | RxJS 7.8 |
| State | Angular Signals |

---

## Services

### Identity Service — `:5001`
Handles authentication, authorization, user management, and role assignment.

**Key endpoints:**
```
POST /api/v1/Auth/register            Register new user (auto-assigned Candidate role)
POST /api/v1/Auth/login               Login — returns JWT + refresh token
POST /api/v1/Auth/refresh-token       Rotate access token using refresh token
POST /api/v1/Auth/logout              Revoke refresh token
POST /api/v1/Auth/forgot-password     Generate password reset token
POST /api/v1/Auth/reset-password      Complete password reset
GET  /api/v1/Users/me                 Current user profile
PATCH /api/v1/Users/{id}/activate     Activate / deactivate user (SystemAdmin)
GET  /api/v1/Roles                    List all roles (SystemAdmin)
POST /api/v1/Roles/assign             Assign role to user (SystemAdmin)
```

**Security features:**
- RSA-2048 signed JWTs (15-minute access tokens, 7-day refresh tokens)
- Refresh token rotation — old token revoked on every refresh
- Reuse detection — if a revoked token is replayed, all user sessions are killed
- Account lockout after 5 failed attempts (15-minute lockout)
- BCrypt password hashing (cost factor 12)
- Soft delete — deactivated users are filtered from all queries

**Database:** `HRMS_IdentityDb`

---

### Employee Service — `:5100`
Manages employee master data, documents, org chart, and employment history.

**Key endpoints:**
```
POST   /api/v1/employees                        Create employee (Manager/SystemAdmin)
GET    /api/v1/employees                        List with filters (dept, status, search, page)
GET    /api/v1/employees/{id}                   Full profile
PUT    /api/v1/employees/{id}                   Update profile (Manager/SystemAdmin)
PATCH  /api/v1/employees/{id}/status            Change status (Manager/SystemAdmin)
GET    /api/v1/employees/me                     Current user's own profile
PUT    /api/v1/employees/me                     Update own profile (limited fields)
GET    /api/v1/employees/org-chart              Reporting hierarchy
POST   /api/v1/admin/sync-users-to-employees    Sync Identity users → Employee profiles (SystemAdmin)
```

**Employee status lifecycle:**
```
Active → Probation → NoticePeriod → Suspended → Resigned → Terminated → Alumni
```

**Source types:** `DirectHire` | `CandidateHire` | `ManualEntry`

**Database:** `HRMS_EmployeeDb`

---

### Workforce Service — `:5003`
Manages attendance, leave requests, leave balances, and shifts.

**Key endpoints:**
```
POST  /api/v1/Attendance/punch-in               Clock in (Employee only)
POST  /api/v1/Attendance/punch-out              Clock out (Employee only)
GET   /api/v1/Attendance/my?month=5&year=2026   My attendance records

POST  /api/v1/Leave/apply                       Apply for leave (Employee)
GET   /api/v1/Leave                             List leave requests
PATCH /api/v1/Leave/requests/{id}/approve       Approve leave (Manager/SystemAdmin)
PATCH /api/v1/Leave/requests/{id}/reject        Reject leave with reason (Manager/SystemAdmin)
PATCH /api/v1/Leave/requests/{id}/cancel        Cancel own pending leave

GET   /api/v1/LeaveBalance/{employeeId}         Leave balances per employee
POST  /api/v1/LeaveBalance/set                  Set balance (Manager/SystemAdmin)

GET   /api/v1/Shift                             List shifts
POST  /api/v1/Shift                             Create shift
```

**Leave types:** Sick (10d) | Casual (12d) | Earned (15d) | Unpaid (unlimited)

**Database:** `HRMS_WorkforceDb`

---

### Payroll Service — `:5088`
Handles salary structures, payroll runs, and the multi-step approval saga.

**Key endpoints:**
```
GET   /api/v1/payroll/components                      List salary components
POST  /api/v1/payroll/components                      Create component (PayrollAdmin/SystemAdmin)
GET   /api/v1/payroll/structures                      List salary structures
POST  /api/v1/payroll/structures                      Create structure (PayrollAdmin/SystemAdmin)
POST  /api/v1/payroll/employees/{ref}/assign          Assign salary to employee (PayrollAdmin/SystemAdmin)
GET   /api/v1/payroll/employees/{ref}/salary-summary  Current salary info

POST  /api/v1/payroll/runs                            Initiate payroll run (PayrollAdmin/SystemAdmin)
GET   /api/v1/payroll/runs?period=05-2026             Current run for period (non-cancelled only)
GET   /api/v1/payroll/runs/{id}/details               Full run details with employee breakdown
PATCH /api/v1/payroll/runs/{id}/approve-hr            HR approval (Manager/SystemAdmin)
PATCH /api/v1/payroll/runs/{id}/reject-hr             HR rejection → reverts to Draft
PATCH /api/v1/payroll/runs/{id}/approve-finance       Finance approval (PayrollAdmin/SystemAdmin)
PATCH /api/v1/payroll/runs/{id}/reject-finance        Finance rejection → reverts to UnderReview
POST  /api/v1/payroll/runs/{id}/recover               Recover stuck ApprovedByFinance run (PayrollAdmin/SystemAdmin)
```

**Salary computation formula:**
- Gross = Annual CTC / 12 (adjusted for LOP days)
- Basic = 40% of Gross
- PF Employee = 12% of Basic
- ESI Employee = 0.75% of Gross
- TDS = estimated from annualized gross
- Net Pay = Gross − (PF + ESI + TDS)

**Database:** `HRMS_PayrollDb`

---

### Talent Service — `:5112`
Manages recruitment — job requisitions, postings, candidate pipeline, interviews, and offers.

**Key endpoints:**
```
GET   /api/v1/recruitment/jobs                        List open jobs (public, no auth)
POST  /api/v1/recruitment/jobs                        Create job posting (RecruitmentManager/Manager/SystemAdmin)
GET   /api/v1/recruitment/requisitions                List requisitions (Manager/RecruitmentManager/SystemAdmin)
POST  /api/v1/recruitment/requisitions                Create requisition (Manager/RecruitmentManager/SystemAdmin)
PATCH /api/v1/recruitment/requisitions/{id}/approve   Approve/reject requisition (SystemAdmin)

POST  /api/v1/recruitment/candidates/apply            Submit application (public, no auth)
GET   /api/v1/recruitment/candidates/me               My applications by email (authenticated)
PATCH /api/v1/recruitment/candidates/{id}/stage       Move pipeline stage (RecruitmentManager/Manager/SystemAdmin)
                                                      Note: OfferExtended stage blocked — use Create Offer instead

GET   /api/v1/recruitment/jobs/{id}/pipeline          Candidate pipeline for a job
POST  /api/v1/recruitment/offers                      Create offer letter (RecruitmentManager/Manager/SystemAdmin)
PATCH /api/v1/recruitment/offers/{id}/approve         Approve offer → sets stage to OfferExtended (Manager/SystemAdmin)
PATCH /api/v1/recruitment/offers/{id}/respond         Candidate accepts/declines { accept: true/false }
```

**Pipeline stages:** `Applied → Screened → Interview → OfferExtended → Hired | OfferDeclined | Rejected`

**Database:** `HRMS_TalentDb`

---

## Frontend

Angular 21 app with lazy-loaded feature modules and role-based UI rendering.

### Feature Modules

| Module | Route | Description |
|---|---|---|
| Auth | `/auth` | Login, register, password reset |
| Dashboard | `/dashboard` | 6 role-specific dashboards |
| Employee | `/employees` | CRUD, org chart, profile |
| Leave | `/leave` | Apply, approve, balance tracking |
| Attendance | `/attendance` | Punch in/out, monthly records |
| Payroll | `/payroll` | Runs, salary structures, assignment |
| Recruitment | `/recruitment` | Jobs, pipeline, offers |
| Candidate | `/candidate` | Candidate portal |
| ESS | `/ess` | Employee self-service |

### Route Guards

| Guard | Purpose |
|---|---|
| `AuthGuard` | Requires valid JWT |
| `RoleGuard` | Requires specific role(s) via route `data.roles` |
| `RoleRedirectGuard` | Redirects `/` to role-appropriate dashboard |
| `hiredEmployeeGuard` | Blocks candidates from employee-only routes |
| `employeeOnlyGuard` | Restricts `/leave` to Employee, Manager, SystemAdmin only |

### Interceptors

| Interceptor | Purpose |
|---|---|
| `AuthInterceptor` | Injects `Authorization: Bearer <token>` on all requests |
| `ErrorInterceptor` | Global HTTP error handling, suppresses 401 on `/employees/me` |

---

## Roles & Permissions

### Sidebar Navigation

| Role | Visible Menu Items |
|---|---|
| `SystemAdmin` | Dashboard, Employees, Leave, Attendance, Payroll Run, Salary Setup, Requisitions, Pipeline, Open Jobs |
| `Manager` | Dashboard, Employees, Leave (approvals), Attendance, Payroll Run |
| `PayrollAdmin` | Dashboard, Payroll Run, Salary Setup |
| `RecruitmentManager` | Dashboard, Requisitions, Pipeline, Open Jobs |
| `Employee` | Dashboard, My Profile, Leave, Attendance |
| `Candidate` | Dashboard, Open Jobs |

### Page-Level Access Control

| Page / Feature | Employee | Manager | PayrollAdmin | RecruitmentManager | SystemAdmin |
|---|---|---|---|---|---|
| Leave — Apply button | ✅ | ❌ hidden | ❌ no access | ❌ no access | ❌ hidden |
| Leave — Pending Approvals tab | ❌ | ✅ | ❌ | ❌ | ✅ |
| Attendance — Clock In/Out | ✅ | ❌ read-only | ❌ no access | ❌ no access | ❌ read-only |
| Salary Setup — Create/Assign | ❌ access denied | ❌ access denied | ✅ | ❌ access denied | ✅ |
| Employee Detail — Salary tab | Own profile only | ✅ | ✅ | ❌ hidden | ✅ |
| Employee Detail — Status change | ❌ | ✅ | ❌ | ❌ | ✅ |
| Payroll Run — Initiate | ❌ | ❌ | ✅ | ❌ | ✅ |
| Payroll Run — HR Approve | ❌ | ✅ (UnderReview) | ❌ | ❌ | ✅ |
| Payroll Run — Finance Approve | ❌ | ❌ | ✅ (ApprovedByHR) | ❌ | ✅ |
| Requisitions — Approve/Reject | ❌ | ❌ | ❌ | ❌ | ✅ |

### Role Dashboards

| Role | Dashboard Route |
|---|---|
| `SystemAdmin` | `/dashboard/admin` |
| `Manager` | `/dashboard/manager` |
| `PayrollAdmin` | `/dashboard/payroll` |
| `RecruitmentManager` | `/dashboard/recruitment` |
| `Employee` | `/dashboard/employee` |
| `Candidate` | `/candidate/dashboard` |

---

## Getting Started

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- [Node.js 20+](https://nodejs.org/) + npm
- [SQL Server 2022](https://www.microsoft.com/en-us/sql-server) (Express edition works)
- [RabbitMQ](https://www.rabbitmq.com/) (or Docker Desktop for containerized setup)

### Local Development

**1. Start RabbitMQ**
```bash
docker run -d --name hrms-rabbitmq \
  -p 5672:5672 -p 15672:15672 \
  rabbitmq:3.13-management-alpine
```

**2. Start all backend services**

Using the PowerShell launcher (recommended):
```powershell
.\Start-HRMS.ps1
```

Or individually:
```powershell
dotnet run --project backend/src/IdentityService/Identity.API/Identity.API.csproj
dotnet run --project backend/src/EmployeeService/Employee.API/Employee.API.csproj
dotnet run --project backend/src/WorkforceService/Workforce.API/Workforce.API.csproj
dotnet run --project backend/src/PayrollService/Payroll.API/Payroll.API.csproj
dotnet run --project backend/src/TalentService/Talent.API/Talent.API.csproj
dotnet run --project backend/src/Gateway/HRMS.Gateway/HRMS.Gateway.csproj
```

Each service applies EF migrations and seeds data automatically on first startup.

**3. Start the frontend**
```bash
cd frontend
npm install
npm start
```

**4. Open the app**

| URL | Description |
|---|---|
| http://localhost:4200 | Angular frontend |
| http://localhost:5053/swagger | Gateway — aggregated Swagger UI |
| http://localhost:5001 | Identity Service Swagger |
| http://localhost:5100 | Employee Service Swagger |
| http://localhost:5003 | Workforce Service Swagger |
| http://localhost:5088 | Payroll Service Swagger |
| http://localhost:5112 | Talent Service Swagger |
| http://localhost:15672 | RabbitMQ Management (guest / guest) |

### Docker

Start the full stack with Docker Compose:
```bash
cd backend
docker-compose up --build
```

This starts SQL Server, RabbitMQ, all 5 microservices, and the Gateway. The frontend must still be run locally (`npm start`).

> Docker uses Linux containers. Ensure Docker Desktop is set to Linux engine mode.

---

## Default Credentials

Seeded automatically on first startup:

| Role | Email | Password |
|---|---|---|
| SystemAdmin | `admin@peoplecore.in` | `Admin@PeopleCore#2024` |
| Manager | `priya.mehta@peoplecore.in` | `Priya@M3hta#2024` |
| PayrollAdmin | `vikram.nair@peoplecore.in` | `V1kram@Na1r#2024` |
| RecruitmentManager | `raj.admin@peoplecore.com` | `R@jAdmin#2026$Core` |
| Employee | `rahul.sharma@peoplecore.in` | `R@hul$Sh@rma#2024` |
| Candidate | `devikaes@gmail.com` | `Dev1ka@2024#ES` |

---

## API Gateway

The Ocelot gateway at `:5053` is the single entry point for all API calls from the frontend.

**Route mapping:**

| Upstream Path | Downstream Service |
|---|---|
| `/api/v1/Auth/*` | Identity `:5001` |
| `/api/v1/Users/*` | Identity `:5001` |
| `/api/v1/Roles/*` | Identity `:5001` |
| `/api/v1/employees/*` | Employee `:5100` |
| `/api/v1/admin/*` | Employee `:5100` |
| `/api/v1/Attendance/*` | Workforce `:5003` |
| `/api/v1/Leave/*` | Workforce `:5003` |
| `/api/v1/LeaveBalance/*` | Workforce `:5003` |
| `/api/v1/Shift/*` | Workforce `:5003` |
| `/api/v1/payroll/*` | Payroll `:5088` |
| `/api/v1/recruitment/*` | Talent `:5112` |

JWT authentication is enforced on all routes except:
- `GET /api/v1/recruitment/jobs` (public job listings)
- `POST /api/v1/recruitment/candidates/apply` (public application submission)

**Swagger aggregation** — all service docs accessible from one UI:
```
http://localhost:5053/swagger  →  use the dropdown to switch between services
```

---

## Database

Each service owns its own database (database-per-service pattern):

| Service | Database |
|---|---|
| Identity | `HRMS_IdentityDb` |
| Employee | `HRMS_EmployeeDb` |
| Workforce | `HRMS_WorkforceDb` |
| Payroll | `HRMS_PayrollDb` |
| Talent | `HRMS_TalentDb` |

All databases are created and migrated automatically on service startup via `MigrateAsync()`.

**Default local connection string:**
```
Server=localhost\SQLEXPRESS;Trusted_Connection=True;TrustServerCertificate=True;
```

---

## Messaging

Cross-service communication uses **MassTransit** with **RabbitMQ**. All consumers use kebab-case endpoint naming.

### Integration Events

| Event | Publisher | Consumer(s) | Effect |
|---|---|---|---|
| `UserRegisteredEvent` | Identity | Employee | Creates employee profile stub |
| `EmployeeCreatedEvent` | Employee | Workforce, Payroll | Init leave balances; create payroll snapshot |
| `CandidateHiredEvent` | Talent | Employee, Identity | Create EmployeeProfile; assign Employee role |
| `LeaveApprovedEvent` | Workforce | Payroll | Record LOP days for payroll deduction |
| `AttendanceMarkedEvent` | Workforce | Payroll | Attendance data for payroll |
| `PayrollProcessedEvent` | Payroll | — | Downstream notification |

### Payroll Saga

The payroll workflow is orchestrated by a **MassTransit state machine saga** persisted in `PayrollSagaStates`:

```
InitiatePayrollRunCommand  (PayrollAdmin triggers)
  → StartPayrollComputationCommand  (auto)
  → PayrollComputationCompletedEvent  (auto)
  → [UnderReview — awaits HR approval]
  → ApprovePayrollByHRCommand  (Manager/SystemAdmin)
  → [ApprovedByHR — awaits Finance approval]
  → ApprovePayrollByFinanceCommand  (PayrollAdmin/SystemAdmin)
  → GeneratePayslipsCommand  (auto)
  → PayslipsGeneratedEvent  (auto)
  → DisbursePayrollCommand  (auto)
  → PayrollDisbursedEvent  →  saga finalizes (immutable)
```

Rejection at any step reverts to the previous state:
- HR rejects → reverts to `Draft`
- Finance rejects → reverts to `UnderReview`

If a run gets stuck at `ApprovedByFinance` with no active saga (e.g. after a service restart), use the recovery endpoint:
```
POST /api/v1/payroll/runs/{id}/recover
```

---

## Payroll Workflow

### One-time Setup (per employee)

```
1. Create Salary Structure   →  POST /api/v1/payroll/structures
2. Assign Salary to Employee →  POST /api/v1/payroll/employees/{ref}/assign
   { structureId, ctc, effectiveFrom, revisionReason }
```

A single payroll run covers **all employees** with an active salary assignment. You do not run payroll per employee.

### Monthly Run

```
1. PayrollAdmin initiates  →  POST /api/v1/payroll/runs  { period: "05-2026", payGroup: "All" }
2. System computes salaries for all employees  (automatic, ~8 seconds)
3. Manager/SystemAdmin approves HR   →  PATCH .../approve-hr
4. PayrollAdmin/SystemAdmin approves Finance  →  PATCH .../approve-finance
5. Payslips generated  (automatic)
6. Payroll disbursed and locked  (automatic)
```

The frontend auto-loads the current month's run on page open. Changing the period field loads that month's run (or shows empty if none exists).

---

## Leave Approval Rules

| Applicant Role | Who can Approve / Reject |
|---|---|
| `Employee` | `Manager` or `SystemAdmin` |
| `Manager` | `SystemAdmin` only |
| `PayrollAdmin` | `SystemAdmin` only |
| `RecruitmentManager` | `SystemAdmin` only |

Additional rules:
- Self-approval is blocked — you cannot approve your own leave
- Leave must be `Pending` to be actioned
- Rejection requires a reason
- Insufficient balance returns an error (except Unpaid leave)

---

## Candidate-to-Employee Flow

```
1. Candidate registers  →  auto-assigned Candidate role in Identity
2. Candidate browses open jobs  →  GET /api/v1/recruitment/jobs  (public)
3. Candidate applies  →  POST /api/v1/recruitment/candidates/apply  (public)
4. RecruitmentManager moves through pipeline:
   Applied → Screened → Interview
   (OfferExtended stage cannot be set manually — must go through offer creation)
5. RecruitmentManager creates offer  →  POST /api/v1/recruitment/offers
6. Manager/SystemAdmin approves offer  →  PATCH .../offers/{id}/approve
   (sets stage to OfferExtended, links offerId to candidate)
7. Candidate sees Accept/Decline buttons on their dashboard
8. Candidate accepts  →  PATCH .../offers/{id}/respond  { accept: true }
9. CandidateHiredEvent published automatically
10. Employee Service creates EmployeeProfile (SourceType = CandidateHire)
11. Identity Service upgrades role: Candidate → Employee
12. Candidate dashboard shows "Hired — Welcome aboard!"
```

---

## Project Structure

```
HRMS/
├── backend/
│   ├── src/
│   │   ├── BuildingBlocks/
│   │   │   ├── HRMS.Messaging/        # Integration events, MassTransit contracts
│   │   │   └── HRMS.Shared/           # Result<T>, shared constants, roles
│   │   ├── IdentityService/
│   │   │   ├── Identity.API/          # Controllers, Program.cs (port 5001)
│   │   │   ├── Identity.Application/  # MediatR handlers, DTOs, consumers
│   │   │   ├── Identity.Domain/       # User, Role, RefreshToken entities
│   │   │   └── Identity.Infrastructure/ # EF Core, BCrypt, JWT, MassTransit
│   │   ├── EmployeeService/
│   │   │   ├── Employee.API/          # port 5100
│   │   │   ├── Employee.Application/
│   │   │   ├── Employee.Domain/       # EmployeeProfile, EmergencyContact, etc.
│   │   │   └── Employee.Infrastructure/
│   │   ├── WorkforceService/
│   │   │   ├── Workforce.API/         # port 5003
│   │   │   ├── Workforce.Application/
│   │   │   ├── Workforce.Domain/      # LeaveRequest, LeaveBalance, Attendance
│   │   │   └── Workforce.Infrastructure/
│   │   ├── PayrollService/
│   │   │   ├── Payroll.API/           # port 5088
│   │   │   ├── Payroll.Application/
│   │   │   ├── Payroll.Domain/        # PayrollRun, SalaryStructure, etc.
│   │   │   └── Payroll.Infrastructure/ # Saga, consumers, EF Core
│   │   ├── TalentService/
│   │   │   ├── Talent.API/            # port 5112
│   │   │   ├── Talent.Application/
│   │   │   ├── Talent.Domain/         # Candidate, JobPosting, Offer, Interview
│   │   │   └── Talent.Infrastructure/
│   │   └── Gateway/
│   │       └── HRMS.Gateway/          # Ocelot config, JWT validation (port 5053)
│   ├── scripts/                       # SQL utility scripts
│   ├── tests/                         # Unit tests per service
│   ├── docker-compose.yml             # Full stack Docker setup
│   └── .env                           # SQL password + JWT RSA keys
├── frontend/
│   └── src/app/
│       ├── auth/                      # Login, register, password reset
│       ├── candidate/                 # Candidate portal
│       ├── core/                      # Guards, interceptors, services, constants
│       │   └── guards/
│       │       ├── auth.guard.ts
│       │       ├── role.guard.ts
│       │       ├── role-redirect.guard.ts
│       │       ├── hired-employee.guard.ts
│       │       └── employee-only.guard.ts  # Restricts /leave to Employee/Manager/SystemAdmin
│       ├── dashboard/                 # 6 role-specific dashboards
│       ├── employee/                  # Employee CRUD, org chart
│       ├── leave/                     # Leave management
│       ├── attendance/                # Attendance tracking
│       ├── payroll/                   # Payroll runs, salary setup
│       ├── recruitment/               # Jobs, pipeline, offers
│       ├── shared/                    # Sidebar, navbar, pipes, components
│       └── ess/                       # Employee self-service
├── Start-HRMS.ps1                     # One-click local startup script
└── README.md
```

---

## Environment Variables

The `backend/.env` file is used by Docker Compose:

| Variable | Description |
|---|---|
| `SA_PASSWORD` | SQL Server SA password |
| `JWT_ISSUER` | JWT issuer claim (`HRMS.IdentityService`) |
| `JWT_AUDIENCE` | JWT audience claim (`HRMS.Client`) |
| `JWT_EXPIRY_MINUTES` | Access token lifetime in minutes (default: 15) |
| `JWT_RSA_PUBLIC_KEY` | RSA-2048 public key XML — shared with all services for token validation |
| `JWT_RSA_PRIVATE_KEY` | RSA-2048 private key XML — Identity Service only, for token signing |

For local development, keys are embedded in each service's `appsettings.json`.

> **Security:** Never commit production keys. Rotate the RSA key pair before any production deployment.

---

## Known Limitations

- **Working days** are hardcoded to 22 per month in payroll computation. A calendar service integration is planned.
- **LOP deduction** requires the Workforce service to publish `LeaveApprovedEvent` with `IsUnpaid = true`. Unpaid leave is tracked but the payroll deduction depends on the LOP record being written.
- **Payslip PDFs** use placeholder URLs (`blob.example.com`). Production would integrate QuestPDF + Azure Blob Storage.
- **Email notifications** — password reset tokens are returned directly in the API response (dev/testing mode). Production requires SMTP integration.
- **MFA** — fields exist on the User entity (`IsMfaEnabled`, `MfaSecret`) but enforcement is not yet wired up.
- **Payroll saga recovery** — if a run reaches `ApprovedByFinance` but the saga instance is lost (e.g. after a crash), use `POST /api/v1/payroll/runs/{id}/recover` to complete disbursement manually.
- **Performance module** (appraisals, goals) — UI partially built, backend endpoints incomplete.
- **Offboarding** (resignation → FnF settlement) — event consumer exists, full workflow incomplete.

---

## License

Private — All rights reserved.
