# Use Case Diagrams - PeopleCore HRMS

## Table of Contents
1. [System Overview](#1-system-overview)
2. [Actor Definitions](#2-actor-definitions)
3. [Global System Use Cases](#3-global-system-use-cases)
4. [Identity & Authentication](#4-identity--authentication)
5. [Employee Management](#5-employee-management)
6. [Leave Management](#6-leave-management)
7. [Attendance Management](#7-attendance-management)
8. [Payroll Management](#8-payroll-management)
9. [Recruitment & Hiring](#9-recruitment--hiring)
10. [Use Case Specifications](#10-use-case-specifications)

---

## 1. System Overview

PeopleCore HRMS provides comprehensive HR management capabilities across six primary domains:
- **Identity & Access Management**
- **Employee Lifecycle Management**
- **Leave & Attendance Tracking**
- **Payroll Processing**
- **Recruitment & Onboarding**
- **Performance Management** (Planned)

---

## 2. Actor Definitions

### 2.1 Primary Actors

| Actor | Description | Access Level |
|-------|-------------|--------------|
| **System Admin** | Full system access, manages all configurations | Highest |
| **Manager** | Manages team, approves leaves and payroll | High |
| **Payroll Admin** | Manages salary structures and payroll runs | Medium |
| **Recruitment Manager** | Manages hiring process and candidates | Medium |
| **Employee** | Self-service access to personal data | Low |
| **Candidate** | External user applying for jobs | Minimal |

### 2.2 Actor Hierarchy

```mermaid
flowchart TD
    SystemAdmin[System Admin<br/>Full Access]
    Manager[Manager<br/>Team Management]
    PayrollAdmin[Payroll Admin<br/>Payroll Operations]
    RecManager[Recruitment Manager<br/>Hiring Operations]
    Employee[Employee<br/>Self Service]
    Candidate[Candidate<br/>Job Applications]
    
    SystemAdmin -.->|Inherits| Manager
    SystemAdmin -.->|Inherits| PayrollAdmin
    SystemAdmin -.->|Inherits| RecManager
    Manager -.->|Inherits| Employee
    
    style SystemAdmin fill:#ff6b6b
    style Manager fill:#4ecdc4
    style PayrollAdmin fill:#95e1d3
    style RecManager fill:#f38181
    style Employee fill:#ffd93d
    style Candidate fill:#c7ceea
```

---

## 3. Global System Use Cases

```mermaid
flowchart TB
    subgraph Actors
        SysAdmin([System Admin])
        Manager([Manager])
        PayAdmin([Payroll Admin])
        RecManager([Recruitment Manager])
        Employee([Employee])
        Candidate([Candidate])
    end
    
    subgraph HRMS["PeopleCore HRMS System"]
        direction TB
        
        subgraph Auth["Authentication & Authorization"]
            Login(Login)
            Logout(Logout)
            RefreshToken(Refresh Token)
            ResetPassword(Reset Password)
        end
        
        subgraph EmpMgmt["Employee Management"]
            ViewProfile(View Profile)
            UpdateProfile(Update Profile)
            ManageEmployees(Manage Employees)
            ViewOrgChart(View Org Chart)
            ManageDocuments(Manage Documents)
        end
        
        subgraph LeaveMgmt["Leave Management"]
            ApplyLeave(Apply Leave)
            ViewLeaveBalance(View Leave Balance)
            ApproveLeave(Approve Leave)
            RejectLeave(Reject Leave)
            CancelLeave(Cancel Leave)
        end
        
        subgraph AttMgmt["Attendance Management"]
            PunchIn(Punch In)
            PunchOut(Punch Out)
            ViewAttendance(View Attendance)
            ManageShifts(Manage Shifts)
        end
        
        subgraph PayMgmt["Payroll Management"]
            ConfigureSalary(Configure Salary Structure)
            AssignSalary(Assign Salary)
            InitiatePayroll(Initiate Payroll Run)
            ApprovePayrollHR(Approve Payroll - HR)
            ApprovePayrollFin(Approve Payroll - Finance)
            ViewPayslip(View Payslip)
        end
        
        subgraph RecMgmt["Recruitment Management"]
            CreateRequisition(Create Job Requisition)
            ApproveRequisition(Approve Requisition)
            PostJob(Post Job)
            ApplyJob(Apply for Job)
            ManagePipeline(Manage Candidate Pipeline)
            ScheduleInterview(Schedule Interview)
            CreateOffer(Create Offer)
            ApproveOffer(Approve Offer)
            RespondOffer(Accept/Decline Offer)
        end
    end
    
    %% System Admin Access
    SysAdmin --> Login & Logout & RefreshToken & ResetPassword
    SysAdmin --> ViewProfile & UpdateProfile & ManageEmployees & ViewOrgChart & ManageDocuments
    SysAdmin --> ApplyLeave & ViewLeaveBalance & ApproveLeave & RejectLeave & CancelLeave
    SysAdmin --> PunchIn & PunchOut & ViewAttendance & ManageShifts
    SysAdmin --> ConfigureSalary & AssignSalary & InitiatePayroll & ApprovePayrollHR & ApprovePayrollFin & ViewPayslip
    SysAdmin --> CreateRequisition & ApproveRequisition & PostJob & ManagePipeline & ScheduleInterview & CreateOffer & ApproveOffer
    
    %% Manager Access
    Manager --> Login & Logout & RefreshToken & ResetPassword
    Manager --> ViewProfile & UpdateProfile & ManageEmployees & ViewOrgChart
    Manager --> ApplyLeave & ViewLeaveBalance & ApproveLeave & RejectLeave & CancelLeave
    Manager --> PunchIn & PunchOut & ViewAttendance
    Manager --> ApprovePayrollHR & ViewPayslip
    Manager --> CreateRequisition & ApproveOffer
    
    %% Payroll Admin Access
    PayAdmin --> Login & Logout & RefreshToken
    PayAdmin --> ConfigureSalary & AssignSalary & InitiatePayroll & ApprovePayrollFin & ViewPayslip
    
    %% Recruitment Manager Access
    RecManager --> Login & Logout & RefreshToken
    RecManager --> CreateRequisition & PostJob & ManagePipeline & ScheduleInterview & CreateOffer
    
    %% Employee Access
    Employee --> Login & Logout & RefreshToken & ResetPassword
    Employee --> ViewProfile & UpdateProfile & ManageDocuments
    Employee --> ApplyLeave & ViewLeaveBalance & CancelLeave
    Employee --> PunchIn & PunchOut & ViewAttendance
    Employee --> ViewPayslip
    
    %% Candidate Access
    Candidate --> Login & Logout & RefreshToken & ResetPassword
    Candidate --> ApplyJob & RespondOffer
```

---

## 4. Identity & Authentication

### 4.1 Authentication Use Cases

```mermaid
flowchart LR
    subgraph Actors
        User([All Users])
    end
    
    subgraph AuthSystem["Authentication System"]
        Login(UC-01: Login)
        Logout(UC-02: Logout)
        RefreshToken(UC-03: Refresh Token)
        ForgotPassword(UC-04: Forgot Password)
        ResetPassword(UC-05: Reset Password)
        ChangePassword(UC-06: Change Password)
    end
    
    User --> Login
    User --> Logout
    User --> RefreshToken
    User --> ForgotPassword
    User --> ResetPassword
    User --> ChangePassword
    
    Login -.->|includes| RefreshToken
    ForgotPassword -.->|extends| ResetPassword
```

---

## 5. Employee Management

### 5.1 Employee CRUD Use Cases

```mermaid
flowchart LR
    subgraph Actors
        SysAdmin([System Admin])
        Manager([Manager])
        Employee([Employee])
    end
    
    subgraph EmployeeSystem["Employee Management System"]
        CreateEmployee(UC-10: Create Employee)
        ViewEmployee(UC-11: View Employee)
        UpdateEmployee(UC-12: Update Employee)
        DeactivateEmployee(UC-13: Deactivate Employee)
        ViewOrgChart(UC-14: View Org Chart)
        ManageDocuments(UC-15: Manage Documents)
        ViewHistory(UC-16: View Employment History)
        ManageEmergency(UC-17: Manage Emergency Contacts)
    end
    
    SysAdmin --> CreateEmployee
    SysAdmin --> ViewEmployee
    SysAdmin --> UpdateEmployee
    SysAdmin --> DeactivateEmployee
    SysAdmin --> ViewOrgChart
    SysAdmin --> ManageDocuments
    SysAdmin --> ViewHistory
    SysAdmin --> ManageEmergency
    
    Manager --> ViewEmployee
    Manager --> UpdateEmployee
    Manager --> ViewOrgChart
    
    Employee --> ViewEmployee
    Employee --> UpdateEmployee
    Employee --> ManageDocuments
    Employee --> ManageEmergency
    
    UpdateEmployee -.->|includes| ViewHistory
```

---

## 6. Leave Management

### 6.1 Leave Application & Approval

```mermaid
flowchart TB
    subgraph Actors
        Employee([Employee])
        Manager([Manager])
        SysAdmin([System Admin])
    end
    
    subgraph LeaveSystem["Leave Management System"]
        ApplyLeave(UC-20: Apply Leave)
        ViewLeaveBalance(UC-21: View Leave Balance)
        ViewLeaveHistory(UC-22: View Leave History)
        CancelLeave(UC-23: Cancel Leave)
        ApproveLeave(UC-24: Approve Leave)
        RejectLeave(UC-25: Reject Leave)
        ViewPendingLeaves(UC-26: View Pending Leaves)
        SetLeaveBalance(UC-27: Set Leave Balance)
    end
    
    Employee --> ApplyLeave
    Employee --> ViewLeaveBalance
    Employee --> ViewLeaveHistory
    Employee --> CancelLeave
    
    Manager --> ApproveLeave
    Manager --> RejectLeave
    Manager --> ViewPendingLeaves
    
    SysAdmin --> ApproveLeave
    SysAdmin --> RejectLeave
    SysAdmin --> ViewPendingLeaves
    SysAdmin --> SetLeaveBalance
    
    ApplyLeave -.->|includes| ViewLeaveBalance
    ApproveLeave -.->|extends| RejectLeave
```

### 6.2 Leave Approval Rules

```mermaid
flowchart TD
    Start[Leave Application] --> CheckRole{Applicant Role?}
    
    CheckRole -->|Employee| ManagerApprove[Manager or<br/>System Admin<br/>can approve]
    CheckRole -->|Manager| AdminApprove[Only System Admin<br/>can approve]
    CheckRole -->|PayrollAdmin| AdminApprove
    CheckRole -->|RecManager| AdminApprove
    
    ManagerApprove --> CheckSelf{Self Approval?}
    CheckSelf -->|Yes| Reject[Reject: Cannot<br/>approve own leave]
    CheckSelf -->|No| CheckBalance{Sufficient<br/>Balance?}
    
    AdminApprove --> CheckBalance
    
    CheckBalance -->|No & Not Unpaid| Reject2[Reject: Insufficient<br/>balance]
    CheckBalance -->|Yes or Unpaid| Approve[Approve Leave]
    
    Approve --> DeductBalance[Deduct from Balance]
    DeductBalance --> CheckUnpaid{Unpaid Leave?}
    
    CheckUnpaid -->|Yes| RecordLOP[Record LOP<br/>for Payroll]
    CheckUnpaid -->|No| End[Complete]
    RecordLOP --> End
```

---

## 7. Attendance Management

### 7.1 Attendance Tracking

```mermaid
flowchart LR
    subgraph Actors
        Employee([Employee])
        Manager([Manager])
        SysAdmin([System Admin])
    end
    
    subgraph AttendanceSystem["Attendance Management System"]
        PunchIn(UC-30: Punch In)
        PunchOut(UC-31: Punch Out)
        ViewMyAttendance(UC-32: View My Attendance)
        ViewTeamAttendance(UC-33: View Team Attendance)
        ManageShifts(UC-34: Manage Shifts)
        GenerateReport(UC-35: Generate Attendance Report)
    end
    
    Employee --> PunchIn
    Employee --> PunchOut
    Employee --> ViewMyAttendance
    
    Manager --> ViewTeamAttendance
    Manager --> GenerateReport
    
    SysAdmin --> ViewTeamAttendance
    SysAdmin --> ManageShifts
    SysAdmin --> GenerateReport
    
    PunchIn -.->|extends| PunchOut
    ViewTeamAttendance -.->|includes| GenerateReport
```

### 7.2 Attendance Rules

```mermaid
flowchart TD
    Start[Employee Action] --> Action{Action Type?}
    
    Action -->|Punch In| CheckIn{Already<br/>Punched In?}
    Action -->|Punch Out| CheckOut{Already<br/>Punched Out?}
    
    CheckIn -->|Yes| Error1[Error: Already<br/>punched in today]
    CheckIn -->|No| RecordIn[Record Check-In Time]
    
    RecordIn --> CheckLate{After 9:30 AM?}
    CheckLate -->|Yes| MarkLate[Mark as Late]
    CheckLate -->|No| Success1[Success]
    MarkLate --> Success1
    
    CheckOut -->|Yes| Error2[Error: Already<br/>punched out]
    CheckOut -->|No| CheckInExists{Punch In<br/>Record Exists?}
    
    CheckInExists -->|No| Error3[Error: No punch<br/>in record]
    CheckInExists -->|Yes| RecordOut[Record Check-Out Time]
    
    RecordOut --> CalcHours[Calculate Work Hours]
    CalcHours --> CheckEarly{Before 6:00 PM?}
    
    CheckEarly -->|Yes| MarkEarly[Mark as Early Leave]
    CheckEarly -->|No| Success2[Success]
    MarkEarly --> Success2
```

---

## 8. Payroll Management

### 8.1 Payroll Configuration

```mermaid
flowchart LR
    subgraph Actors
        PayAdmin([Payroll Admin])
        SysAdmin([System Admin])
    end
    
    subgraph PayrollConfig["Payroll Configuration"]
        CreateStructure(UC-40: Create Salary Structure)
        AddComponent(UC-41: Add Salary Component)
        AssignSalary(UC-42: Assign Salary to Employee)
        ViewSalary(UC-43: View Salary Details)
        RevisionSalary(UC-44: Salary Revision)
    end
    
    PayAdmin --> CreateStructure
    PayAdmin --> AddComponent
    PayAdmin --> AssignSalary
    PayAdmin --> ViewSalary
    PayAdmin --> RevisionSalary
    
    SysAdmin --> CreateStructure
    SysAdmin --> AddComponent
    SysAdmin --> AssignSalary
    SysAdmin --> ViewSalary
    SysAdmin --> RevisionSalary
    
    CreateStructure -.->|includes| AddComponent
    RevisionSalary -.->|extends| AssignSalary
```

### 8.2 Payroll Processing

```mermaid
flowchart TB
    subgraph Actors
        PayAdmin([Payroll Admin])
        Manager([Manager])
        SysAdmin([System Admin])
        Employee([Employee])
    end
    
    subgraph PayrollProcess["Payroll Processing"]
        InitiateRun(UC-50: Initiate Payroll Run)
        ComputeSalaries(UC-51: Compute Salaries)
        ApproveHR(UC-52: Approve Payroll - HR)
        ApproveFin(UC-53: Approve Payroll - Finance)
        RejectPayroll(UC-54: Reject Payroll)
        GeneratePayslips(UC-55: Generate Payslips)
        DisbursePayroll(UC-56: Disburse Payroll)
        ViewPayslip(UC-57: View Payslip)
        RecoverRun(UC-58: Recover Stuck Run)
    end
    
    PayAdmin --> InitiateRun
    PayAdmin --> ApproveFin
    PayAdmin --> RejectPayroll
    PayAdmin --> RecoverRun
    
    Manager --> ApproveHR
    Manager --> RejectPayroll
    
    SysAdmin --> InitiateRun
    SysAdmin --> ApproveHR
    SysAdmin --> ApproveFin
    SysAdmin --> RejectPayroll
    SysAdmin --> RecoverRun
    
    Employee --> ViewPayslip
    
    InitiateRun -.->|triggers| ComputeSalaries
    ComputeSalaries -.->|requires| ApproveHR
    ApproveHR -.->|requires| ApproveFin
    ApproveFin -.->|triggers| GeneratePayslips
    GeneratePayslips -.->|triggers| DisbursePayroll
```

### 8.3 Payroll Approval Workflow

```mermaid
stateDiagram-v2
    [*] --> Draft: Payroll Admin<br/>Initiates Run
    
    Draft --> Computing: System<br/>Computes Salaries
    Computing --> UnderReview: Computation<br/>Complete
    
    UnderReview --> ApprovedByHR: Manager/Admin<br/>Approves (HR)
    UnderReview --> Draft: Manager/Admin<br/>Rejects
    
    ApprovedByHR --> ApprovedByFinance: Payroll Admin<br/>Approves (Finance)
    ApprovedByHR --> UnderReview: Payroll Admin<br/>Rejects
    
    ApprovedByFinance --> Disbursed: System<br/>Generates & Disburses
    
    Disbursed --> [*]: Complete<br/>(Immutable)
```

---

## 9. Recruitment & Hiring

### 9.1 Job Requisition & Posting

```mermaid
flowchart LR
    subgraph Actors
        Manager([Manager])
        RecManager([Recruitment Manager])
        SysAdmin([System Admin])
    end
    
    subgraph RequisitionSystem["Requisition Management"]
        CreateReq(UC-60: Create Job Requisition)
        ApproveReq(UC-61: Approve Requisition)
        RejectReq(UC-62: Reject Requisition)
        PostJob(UC-63: Post Job)
        CloseJob(UC-64: Close Job)
    end
    
    Manager --> CreateReq
    
    RecManager --> CreateReq
    RecManager --> PostJob
    RecManager --> CloseJob
    
    SysAdmin --> ApproveReq
    SysAdmin --> RejectReq
    SysAdmin --> PostJob
    SysAdmin --> CloseJob
    
    CreateReq -.->|requires| ApproveReq
    ApproveReq -.->|enables| PostJob
```

### 9.2 Candidate Management

```mermaid
flowchart TB
    subgraph Actors
        Candidate([Candidate])
        RecManager([Recruitment Manager])
        Manager([Manager])
        SysAdmin([System Admin])
    end
    
    subgraph CandidateSystem["Candidate Management"]
        ApplyJob(UC-70: Apply for Job)
        ViewApplications(UC-71: View My Applications)
        UpdateStage(UC-72: Update Candidate Stage)
        ScheduleInterview(UC-73: Schedule Interview)
        RecordFeedback(UC-74: Record Interview Feedback)
        CreateOffer(UC-75: Create Offer Letter)
        ApproveOffer(UC-76: Approve Offer)
        RespondOffer(UC-77: Accept/Decline Offer)
    end
    
    Candidate --> ApplyJob
    Candidate --> ViewApplications
    Candidate --> RespondOffer
    
    RecManager --> UpdateStage
    RecManager --> ScheduleInterview
    RecManager --> RecordFeedback
    RecManager --> CreateOffer
    
    Manager --> ApproveOffer
    
    SysAdmin --> UpdateStage
    SysAdmin --> ScheduleInterview
    SysAdmin --> RecordFeedback
    SysAdmin --> CreateOffer
    SysAdmin --> ApproveOffer
    
    ApplyJob -.->|triggers| UpdateStage
    UpdateStage -.->|may trigger| ScheduleInterview
    ScheduleInterview -.->|requires| RecordFeedback
    RecordFeedback -.->|may trigger| CreateOffer
    CreateOffer -.->|requires| ApproveOffer
    ApproveOffer -.->|enables| RespondOffer
```

### 9.3 Candidate Pipeline Stages

```mermaid
stateDiagram-v2
    [*] --> Applied: Candidate<br/>Submits Application
    
    Applied --> Screened: Recruiter<br/>Reviews Resume
    Applied --> Rejected: Not Qualified
    
    Screened --> Interview: Recruiter<br/>Schedules Interview
    Screened --> Rejected: Failed Screening
    
    Interview --> OfferExtended: Manager<br/>Approves Offer
    Interview --> Rejected: Failed Interview
    
    OfferExtended --> Hired: Candidate<br/>Accepts Offer
    OfferExtended --> OfferDeclined: Candidate<br/>Declines Offer
    
    Hired --> [*]: Employee<br/>Created
    Rejected --> [*]
    OfferDeclined --> [*]
```

---

## 10. Use Case Specifications

### 10.1 UC-01: Login

**Actor**: All Users  
**Precondition**: User has valid credentials  
**Postcondition**: User is authenticated and receives JWT tokens

**Main Flow**:
1. User enters email and password
2. System validates credentials
3. System generates JWT access token (15 min) and refresh token (7 days)
4. System returns tokens to user
5. User is redirected to role-specific dashboard

**Alternative Flows**:
- **Invalid Credentials**: System increments failed attempt counter, returns error
- **Account Locked**: System returns error after 5 failed attempts
- **Inactive Account**: System returns error

---

### 10.2 UC-20: Apply Leave

**Actor**: Employee  
**Precondition**: Employee is logged in and has leave balance  
**Postcondition**: Leave request is created with Pending status

**Main Flow**:
1. Employee selects leave type, start date, end date, and reason
2. System calculates number of days
3. System checks leave balance
4. System creates leave request with Pending status
5. System sends notification to manager

**Alternative Flows**:
- **Insufficient Balance**: System returns error (except for Unpaid leave)
- **Overlapping Dates**: System returns error if dates overlap with existing leave
- **Invalid Dates**: System returns error if end date is before start date

---

### 10.3 UC-50: Initiate Payroll Run

**Actor**: Payroll Admin, System Admin  
**Precondition**: No active payroll run exists for the period  
**Postcondition**: Payroll run is created and saga is initiated

**Main Flow**:
1. Admin selects period (MM-YYYY) and pay group
2. System creates payroll run with Draft status
3. System initiates payroll saga
4. System computes salaries for all employees (background)
5. System updates run status to UnderReview
6. System notifies HR for approval

**Alternative Flows**:
- **Duplicate Run**: System returns error if run already exists for period
- **No Employees**: System returns error if no employees have salary assignments
- **Computation Failure**: System marks run as Failed and sends alert

---

### 10.4 UC-77: Accept/Decline Offer

**Actor**: Candidate  
**Precondition**: Candidate has received offer letter  
**Postcondition**: Offer status is updated, employee record created (if accepted)

**Main Flow (Accept)**:
1. Candidate clicks "Accept Offer"
2. System updates offer status to Accepted
3. System updates candidate stage to Hired
4. System publishes CandidateHiredEvent
5. Employee Service creates employee record
6. Identity Service upgrades role from Candidate to Employee
7. System sends welcome email

**Alternative Flow (Decline)**:
1. Candidate clicks "Decline Offer"
2. System updates offer status to Declined
3. System updates candidate stage to OfferDeclined
4. System notifies recruitment team

---

## 11. Access Control Matrix

| Use Case | System Admin | Manager | Payroll Admin | Recruitment Manager | Employee | Candidate |
|----------|--------------|---------|---------------|---------------------|----------|-----------|
| Login | ✅ | ✅ | ✅ | ✅ | ✅ | ✅ |
| Create Employee | ✅ | ✅ | ❌ | ❌ | ❌ | ❌ |
| Update Employee | ✅ | ✅ (team) | ❌ | ❌ | ✅ (self) | ❌ |
| Apply Leave | ✅ | ✅ | ✅ | ✅ | ✅ | ❌ |
| Approve Leave | ✅ | ✅ | ❌ | ❌ | ❌ | ❌ |
| Punch In/Out | ✅ | ✅ | ✅ | ✅ | ✅ | ❌ |
| Configure Salary | ✅ | ❌ | ✅ | ❌ | ❌ | ❌ |
| Initiate Payroll | ✅ | ❌ | ✅ | ❌ | ❌ | ❌ |
| Approve Payroll (HR) | ✅ | ✅ | ❌ | ❌ | ❌ | ❌ |
| Approve Payroll (Finance) | ✅ | ❌ | ✅ | ❌ | ❌ | ❌ |
| View Payslip | ✅ | ✅ | ✅ | ❌ | ✅ (self) | ❌ |
| Create Requisition | ✅ | ✅ | ❌ | ✅ | ❌ | ❌ |
| Approve Requisition | ✅ | ❌ | ❌ | ❌ | ❌ | ❌ |
| Post Job | ✅ | ❌ | ❌ | ✅ | ❌ | ❌ |
| Apply for Job | ❌ | ❌ | ❌ | ❌ | ❌ | ✅ |
| Manage Pipeline | ✅ | ❌ | ❌ | ✅ | ❌ | ❌ |
| Create Offer | ✅ | ❌ | ❌ | ✅ | ❌ | ❌ |
| Approve Offer | ✅ | ✅ | ❌ | ❌ | ❌ | ❌ |
| Accept/Decline Offer | ❌ | ❌ | ❌ | ❌ | ❌ | ✅ |

---

## 12. Business Rules

### 12.1 Leave Management Rules
1. Employees cannot apply for leave on past dates
2. Leave balance must be sufficient (except Unpaid leave)
3. Self-approval is not allowed
4. Only Manager or System Admin can approve Employee leaves
5. Only System Admin can approve Manager/Admin leaves
6. Approved leaves cannot be modified (only cancelled)
7. Unpaid leave triggers LOP deduction in payroll

### 12.2 Payroll Rules
1. Only one active payroll run per period
2. Payroll requires two-level approval (HR → Finance)
3. Disbursed payroll is immutable
4. LOP days are deducted from gross salary
5. Statutory deductions (PF, ESI, TDS) are mandatory
6. Payslip generation is automatic after Finance approval

### 12.3 Recruitment Rules
1. Job requisition requires System Admin approval
2. Only approved requisitions can be posted as jobs
3. Candidates can apply only to Open jobs
4. Offer creation requires candidate to be in Interview stage
5. Offer approval requires Manager or System Admin
6. Offer acceptance automatically creates employee record
7. Candidate role is upgraded to Employee role upon hiring

---

## 13. Future Enhancements

### Planned Use Cases
- **Performance Management**: Goal setting, appraisals, feedback
- **Learning & Development**: Training programs, certifications
- **Expense Management**: Reimbursement requests and approvals
- **Asset Management**: Laptop, phone, access card tracking
- **Exit Management**: Resignation, FnF settlement, exit interviews
- **Reports & Analytics**: Custom reports, dashboards, insights