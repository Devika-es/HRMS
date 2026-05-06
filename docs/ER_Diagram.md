# Entity-Relationship (ER) Diagrams - PeopleCore HRMS

This document illustrates the logical database schema for the different microservices. While they are separate databases physically, this shows the conceptual relationships.

---

## 📊 Complete Database Overview

### System-Wide Database Architecture

```mermaid
erDiagram
    %% ========== IDENTITY SERVICE DATABASE ==========
    USER ||--o{ USER_ROLE : "has"
    USER ||--o{ REFRESH_TOKEN : "generates"
    ROLE ||--o{ USER_ROLE : "assigned_to"
    
    USER {
        uniqueidentifier Id PK
        string Email UK
        string UserName
        string FirstName
        string LastName
        string PasswordHash
        string PhoneNumber
        bool IsActive
        bool IsMfaEnabled
        string MfaSecret
        int AccessFailedCount
        datetime LockoutEnd
        uniqueidentifier EmployeeId FK
        datetime CreatedAt
        datetime UpdatedAt
        bool IsDeleted
    }
    
    ROLE {
        uniqueidentifier Id PK
        string Name UK
        string NormalizedName
        string Description
        datetime CreatedAt
    }
    
    USER_ROLE {
        uniqueidentifier UserId FK
        uniqueidentifier RoleId FK
        datetime AssignedAt
    }
    
    REFRESH_TOKEN {
        uniqueidentifier Id PK
        uniqueidentifier UserId FK
        string Token UK
        datetime ExpiresAt
        datetime CreatedAt
        bool IsRevoked
        string RevokedReason
        string ReplacedByToken
    }
    
    %% ========== EMPLOYEE SERVICE DATABASE ==========
    EMPLOYEE_PROFILE ||--o{ EMERGENCY_CONTACT : "has"
    EMPLOYEE_PROFILE ||--o{ EMPLOYEE_DOCUMENT : "owns"
    EMPLOYEE_PROFILE ||--o{ EMPLOYMENT_HISTORY : "records"
    EMPLOYEE_PROFILE ||--o| EMPLOYEE_PROFILE : "reports_to"
    
    EMPLOYEE_PROFILE {
        uniqueidentifier Id PK
        uniqueidentifier UserId FK
        string EmployeeCode UK
        int SourceType
        string FirstName
        string LastName
        string Email UK
        string PersonalEmail
        string Phone
        string Department
        string Designation
        string Branch
        string EmploymentType
        string Gender
        date JoiningDate
        date LastWorkingDate
        int Status
        string ProfilePictureUrl
        uniqueidentifier ReportingManagerId FK
        bool IsOnboardingComplete
        datetime CreatedAt
        datetime UpdatedAt
        bool IsDeleted
    }
    
    EMERGENCY_CONTACT {
        uniqueidentifier Id PK
        uniqueidentifier EmployeeId FK
        string Name
        string Relationship
        string Phone
        string Email
        string Address
        bool IsPrimary
        datetime CreatedAt
        datetime UpdatedAt
        bool IsDeleted
    }
    
    EMPLOYEE_DOCUMENT {
        uniqueidentifier Id PK
        uniqueidentifier EmployeeId FK
        string DocumentType
        string DocumentName
        string DocumentUrl
        datetime UploadedAt
        datetime ExpiryDate
        bool IsVerified
        datetime CreatedAt
        datetime UpdatedAt
        bool IsDeleted
    }
    
    EMPLOYMENT_HISTORY {
        uniqueidentifier Id PK
        uniqueidentifier EmployeeId FK
        string EventType
        string OldValue
        string NewValue
        string Reason
        datetime EffectiveDate
        uniqueidentifier ChangedBy FK
        datetime CreatedAt
        bool IsDeleted
    }
    
    %% ========== WORKFORCE SERVICE DATABASE ==========
    LEAVE_REQUEST }o--|| LEAVE_BALANCE : "deducts_from"
    SHIFT ||--o{ ATTENDANCE_RECORD : "tracks"
    
    LEAVE_REQUEST {
        uniqueidentifier Id PK
        uniqueidentifier EmployeeId FK
        string LeaveType
        date StartDate
        date EndDate
        decimal Days
        string Reason
        int Status
        string RejectionReason
        uniqueidentifier ApprovedBy FK
        datetime ApprovedAt
        datetime CreatedAt
        datetime UpdatedAt
        bool IsDeleted
    }
    
    LEAVE_BALANCE {
        uniqueidentifier Id PK
        uniqueidentifier EmployeeId FK
        string LeaveType
        decimal TotalDays
        decimal UsedDays
        decimal AvailableDays
        int Year
        datetime CreatedAt
        datetime UpdatedAt
        bool IsDeleted
    }
    
    ATTENDANCE_RECORD {
        uniqueidentifier Id PK
        uniqueidentifier EmployeeId FK
        date Date
        time CheckInTime
        time CheckOutTime
        decimal WorkHours
        bool IsLate
        bool IsEarlyLeave
        string Remarks
        uniqueidentifier ShiftId FK
        datetime CreatedAt
        datetime UpdatedAt
        bool IsDeleted
    }
    
    SHIFT {
        uniqueidentifier Id PK
        string ShiftName
        time StartTime
        time EndTime
        decimal WorkHours
        bool IsActive
        datetime CreatedAt
        datetime UpdatedAt
        bool IsDeleted
    }
    
    %% ========== PAYROLL SERVICE DATABASE ==========
    SALARY_STRUCTURE ||--o{ SALARY_COMPONENT : "contains"
    SALARY_STRUCTURE ||--o{ EMPLOYEE_SALARY_ASSIGNMENT : "assigned_to"
    EMPLOYEE_SALARY_ASSIGNMENT ||--o{ EMPLOYEE_PAYROLL_DETAIL : "used_in"
    PAYROLL_RUN ||--o{ EMPLOYEE_PAYROLL_DETAIL : "generates"
    EMPLOYEE_PAYROLL_DETAIL ||--o{ PAYROLL_LINE_ITEM : "broken_into"
    PAYROLL_RUN ||--o| PAYROLL_SAGA_STATE : "orchestrated_by"
    
    SALARY_STRUCTURE {
        uniqueidentifier Id PK
        string StructureName
        string Description
        bool IsActive
        datetime CreatedAt
        datetime UpdatedAt
        bool IsDeleted
    }
    
    SALARY_COMPONENT {
        uniqueidentifier Id PK
        uniqueidentifier StructureId FK
        string ComponentName
        string ComponentType
        decimal Percentage
        decimal FixedAmount
        bool IsTaxable
        bool IsStatutory
        datetime CreatedAt
        datetime UpdatedAt
        bool IsDeleted
    }
    
    EMPLOYEE_SALARY_ASSIGNMENT {
        uniqueidentifier Id PK
        string EmployeeReference
        uniqueidentifier StructureId FK
        decimal AnnualCTC
        date EffectiveFrom
        date EffectiveTo
        string RevisionReason
        bool IsActive
        datetime CreatedAt
        datetime UpdatedAt
        bool IsDeleted
    }
    
    PAYROLL_RUN {
        uniqueidentifier Id PK
        string Period
        string PayGroup
        int Status
        decimal TotalGross
        decimal TotalNet
        int EmployeeCount
        uniqueidentifier InitiatedBy FK
        uniqueidentifier ApprovedByHR FK
        uniqueidentifier ApprovedByFinance FK
        datetime InitiatedAt
        datetime ApprovedByHRAt
        datetime ApprovedByFinanceAt
        datetime DisbursedAt
        datetime CreatedAt
        datetime UpdatedAt
        bool IsDeleted
    }
    
    EMPLOYEE_PAYROLL_DETAIL {
        uniqueidentifier Id PK
        uniqueidentifier PayrollRunId FK
        string EmployeeReference
        uniqueidentifier SalaryAssignmentId FK
        decimal GrossPay
        decimal Deductions
        decimal NetPay
        int WorkingDays
        int LopDays
        string PayslipUrl
        datetime CreatedAt
        datetime UpdatedAt
        bool IsDeleted
    }
    
    PAYROLL_LINE_ITEM {
        uniqueidentifier Id PK
        uniqueidentifier PayrollDetailId FK
        string ComponentName
        string ComponentType
        decimal Amount
        datetime CreatedAt
        bool IsDeleted
    }
    
    PAYROLL_SAGA_STATE {
        uniqueidentifier CorrelationId PK
        string CurrentState
        uniqueidentifier PayrollRunId FK
        string Period
        string PayGroup
        uniqueidentifier InitiatedBy FK
        datetime CreatedAt
        datetime UpdatedAt
        byte[] RowVersion
    }
    
    LEAVE_LOP_RECORD {
        uniqueidentifier Id PK
        string EmployeeReference
        uniqueidentifier LeaveRequestId FK
        date StartDate
        date EndDate
        decimal LopDays
        string Period
        datetime CreatedAt
        bool IsDeleted
    }
    
    EMPLOYEE_PAYROLL_SNAPSHOT {
        uniqueidentifier Id PK
        string EmployeeReference
        string EmployeeCode
        string FullName
        string Email
        string Department
        string Designation
        bool IsActive
        datetime CreatedAt
        datetime UpdatedAt
        bool IsDeleted
    }
    
    %% ========== TALENT SERVICE DATABASE ==========
    JOB_REQUISITION ||--o{ JOB_POSTING : "fulfills"
    JOB_POSTING ||--o{ CANDIDATE : "attracts"
    CANDIDATE ||--o{ INTERVIEW : "attends"
    CANDIDATE ||--o| OFFER : "receives"
    
    JOB_REQUISITION {
        uniqueidentifier Id PK
        string Title
        string Department
        int PositionsRequired
        string Justification
        int Priority
        int Status
        uniqueidentifier RequestedBy FK
        uniqueidentifier ApprovedBy FK
        datetime RequestedAt
        datetime ApprovedAt
        datetime CreatedAt
        datetime UpdatedAt
        bool IsDeleted
    }
    
    JOB_POSTING {
        uniqueidentifier Id PK
        uniqueidentifier RequisitionId FK
        string Title
        string Description
        string Requirements
        string PreferredSkills
        string Department
        string Location
        string EmploymentType
        decimal MinSalary
        decimal MaxSalary
        int Status
        date ClosingDate
        datetime CreatedAt
        datetime UpdatedAt
        bool IsDeleted
    }
    
    CANDIDATE {
        uniqueidentifier Id PK
        uniqueidentifier JobId FK
        string FullName
        string Email UK
        string Phone
        string ResumeUrl
        string CoverLetter
        int Stage
        int Source
        uniqueidentifier OfferId FK
        datetime AppliedAt
        datetime CreatedAt
        datetime UpdatedAt
        bool IsDeleted
    }
    
    INTERVIEW {
        uniqueidentifier Id PK
        uniqueidentifier CandidateId FK
        string InterviewType
        datetime ScheduledAt
        string InterviewerName
        string InterviewerEmail
        string MeetingLink
        string Feedback
        int Rating
        int Status
        datetime CreatedAt
        datetime UpdatedAt
        bool IsDeleted
    }
    
    OFFER {
        uniqueidentifier Id PK
        uniqueidentifier CandidateId FK
        uniqueidentifier JobId FK
        decimal OfferedCTC
        date JoiningDate
        string OfferLetterUrl
        int Status
        datetime SignedAt
        datetime CreatedAt
        datetime UpdatedAt
        bool IsDeleted
    }
    
    %% ========== CROSS-SERVICE LOGICAL REFERENCES ==========
    USER ||..o| EMPLOYEE_PROFILE : "UserId (logical)"
    EMPLOYEE_PROFILE ||..o{ LEAVE_REQUEST : "EmployeeId (logical)"
    EMPLOYEE_PROFILE ||..o{ ATTENDANCE_RECORD : "EmployeeId (logical)"
    EMPLOYEE_PROFILE ||..o{ EMPLOYEE_SALARY_ASSIGNMENT : "EmployeeReference (logical)"
    USER ||..o| CANDIDATE : "UserId (logical)"
```

---


## 📁 Database Schemas by Service

### 1. Identity Service Database

```mermaid
erDiagram
    USER ||--o{ USER_ROLE : "has"
    USER ||--o{ REFRESH_TOKEN : "generates"
    ROLE ||--o{ USER_ROLE : "assigned_to"
    
    USER {
        uniqueidentifier Id PK "Primary Key"
        string Email UK "Unique, Required"
        string UserName "Required"
        string FirstName "Optional"
        string LastName "Optional"
        string PasswordHash "BCrypt, Required"
        string PhoneNumber "Optional"
        bool IsActive "Default: true"
        bool IsMfaEnabled "Default: false"
        string MfaSecret "Optional"
        int AccessFailedCount "Default: 0"
        datetime LockoutEnd "Nullable"
        uniqueidentifier EmployeeId FK "Nullable"
        datetime CreatedAt "Auto"
        datetime UpdatedAt "Auto"
        bool IsDeleted "Default: false"
    }
    
    ROLE {
        uniqueidentifier Id PK "Primary Key"
        string Name UK "Unique, Required"
        string NormalizedName "Uppercase"
        string Description "Optional"
        datetime CreatedAt "Auto"
    }
    
    USER_ROLE {
        uniqueidentifier UserId FK "Composite PK"
        uniqueidentifier RoleId FK "Composite PK"
        datetime AssignedAt "Auto"
    }
    
    REFRESH_TOKEN {
        uniqueidentifier Id PK "Primary Key"
        uniqueidentifier UserId FK "Required"
        string Token UK "Unique, GUID"
        datetime ExpiresAt "7 days"
        datetime CreatedAt "Auto"
        bool IsRevoked "Default: false"
        string RevokedReason "Nullable"
        string ReplacedByToken "Nullable"
    }
```

**Database**: `HRMS_IdentityDb`

**Entities**:
- **USER** - User accounts with authentication details
- **ROLE** - System roles (SystemAdmin, Manager, Employee, Candidate, etc.)
- **USER_ROLE** - Many-to-many mapping between users and roles
- **REFRESH_TOKEN** - JWT refresh tokens for session management

**Key Features**:
- Email-based authentication with password hashing
- Multi-factor authentication support (MFA)
- Account lockout mechanism after failed attempts
- Refresh token rotation for enhanced security
- Soft delete pattern for audit trails

**Indexes**:
- `IX_Users_Email` (Unique)
- `IX_Users_EmployeeId`
- `IX_RefreshTokens_Token` (Unique)
- `IX_RefreshTokens_UserId`

---

### 2. Employee Service Database

```mermaid
erDiagram
    EMPLOYEE_PROFILE ||--o{ EMERGENCY_CONTACT : "has"
    EMPLOYEE_PROFILE ||--o{ EMPLOYEE_DOCUMENT : "owns"
    EMPLOYEE_PROFILE ||--o{ EMPLOYMENT_HISTORY : "records"
    EMPLOYEE_PROFILE ||--o| EMPLOYEE_PROFILE : "reports_to"
    
    EMPLOYEE_PROFILE {
        uniqueidentifier Id PK "Primary Key"
        uniqueidentifier UserId FK "Nullable"
        string EmployeeCode UK "EMP-YYYY-NNNN"
        int SourceType "0=DirectHire, 1=CandidateHire, 2=ManualEntry"
        string FirstName "Required"
        string LastName "Required"
        string Email UK "Unique, Required"
        string PersonalEmail "Optional"
        string Phone "Optional"
        string Department "Required"
        string Designation "Required"
        string Branch "Required"
        string EmploymentType "Full-time/Part-time/Contract"
        string Gender "Optional"
        date JoiningDate "Required"
        date LastWorkingDate "Nullable"
        int Status "0=Active, 1=Probation, etc."
        string ProfilePictureUrl "Nullable"
        uniqueidentifier ReportingManagerId FK "Nullable, Self-ref"
        bool IsOnboardingComplete "Default: false"
        datetime CreatedAt "Auto"
        datetime UpdatedAt "Auto"
        bool IsDeleted "Default: false"
    }
    
    EMERGENCY_CONTACT {
        uniqueidentifier Id PK "Primary Key"
        uniqueidentifier EmployeeId FK "Required"
        string Name "Required"
        string Relationship "Required"
        string Phone "Required"
        string Email "Optional"
        string Address "Optional"
        bool IsPrimary "Default: false"
        datetime CreatedAt "Auto"
        datetime UpdatedAt "Auto"
        bool IsDeleted "Default: false"
    }
    
    EMPLOYEE_DOCUMENT {
        uniqueidentifier Id PK "Primary Key"
        uniqueidentifier EmployeeId FK "Required"
        string DocumentType "ID Proof, Address Proof, etc."
        string DocumentName "Required"
        string DocumentUrl "Required"
        datetime UploadedAt "Auto"
        datetime ExpiryDate "Nullable"
        bool IsVerified "Default: false"
        datetime CreatedAt "Auto"
        datetime UpdatedAt "Auto"
        bool IsDeleted "Default: false"
    }
    
    EMPLOYMENT_HISTORY {
        uniqueidentifier Id PK "Primary Key"
        uniqueidentifier EmployeeId FK "Required"
        string EventType "StatusChange, Promotion, etc."
        string OldValue "Previous value"
        string NewValue "New value"
        string Reason "Optional"
        datetime EffectiveDate "Required"
        uniqueidentifier ChangedBy FK "User who made change"
        datetime CreatedAt "Auto"
        bool IsDeleted "Default: false"
    }
```

**Database**: `HRMS_EmployeeDb`

**Entities**:
- **EMPLOYEE_PROFILE** - Core employee master data
- **EMERGENCY_CONTACT** - Emergency contact information
- **EMPLOYEE_DOCUMENT** - Document storage (ID proof, certificates, etc.)
- **EMPLOYMENT_HISTORY** - Audit trail of all employee changes

**Key Features**:
- Self-referencing organizational hierarchy (ReportingManagerId)
- Three source types: DirectHire, CandidateHire, ManualEntry
- Comprehensive audit trail with employment history
- Document verification workflow
- Soft delete with full audit capability

**Indexes**:
- `IX_Employees_EmployeeCode` (Unique)
- `IX_Employees_Email` (Unique)
- `IX_Employees_UserId`
- `IX_Employees_ReportingManagerId`
- `IX_Employees_Department`
- `IX_EmergencyContacts_EmployeeId`
- `IX_EmployeeDocuments_EmployeeId`
- `IX_EmploymentHistory_EmployeeId`

---

### 3. Workforce Service Database

```mermaid
erDiagram
    LEAVE_REQUEST }o--|| LEAVE_BALANCE : "deducts_from"
    SHIFT ||--o{ ATTENDANCE_RECORD : "tracks"
    
    LEAVE_REQUEST {
        uniqueidentifier Id PK "Primary Key"
        uniqueidentifier EmployeeId FK "Required"
        string LeaveType "Sick, Casual, Earned, Unpaid"
        date StartDate "Required"
        date EndDate "Required"
        decimal Days "Calculated"
        string Reason "Required"
        int Status "0=Pending, 1=Approved, 2=Rejected, 3=Cancelled"
        string RejectionReason "Required if rejected"
        uniqueidentifier ApprovedBy FK "Nullable"
        datetime ApprovedAt "Nullable"
        datetime CreatedAt "Auto"
        datetime UpdatedAt "Auto"
        bool IsDeleted "Default: false"
    }
    
    LEAVE_BALANCE {
        uniqueidentifier Id PK "Primary Key"
        uniqueidentifier EmployeeId FK "Required"
        string LeaveType "Sick, Casual, Earned, Unpaid"
        decimal TotalDays "Annual allocation"
        decimal UsedDays "Consumed"
        decimal AvailableDays "Remaining"
        int Year "Calendar year"
        datetime CreatedAt "Auto"
        datetime UpdatedAt "Auto"
        bool IsDeleted "Default: false"
    }
    
    ATTENDANCE_RECORD {
        uniqueidentifier Id PK "Primary Key"
        uniqueidentifier EmployeeId FK "Required"
        date Date "Required, Unique per employee"
        time CheckInTime "Required"
        time CheckOutTime "Nullable"
        decimal WorkHours "Calculated"
        bool IsLate "After 9:30 AM"
        bool IsEarlyLeave "Before 6:00 PM"
        string Remarks "Optional"
        uniqueidentifier ShiftId FK "Nullable"
        datetime CreatedAt "Auto"
        datetime UpdatedAt "Auto"
        bool IsDeleted "Default: false"
    }
    
    SHIFT {
        uniqueidentifier Id PK "Primary Key"
        string ShiftName "Morning, Evening, Night"
        time StartTime "Required"
        time EndTime "Required"
        decimal WorkHours "8.0, 9.0, etc."
        bool IsActive "Default: true"
        datetime CreatedAt "Auto"
        datetime UpdatedAt "Auto"
        bool IsDeleted "Default: false"
    }
```

**Database**: `HRMS_WorkforceDb`

**Entities**:
- **LEAVE_REQUEST** - Leave applications and approvals
- **LEAVE_BALANCE** - Annual leave balances per employee
- **ATTENDANCE_RECORD** - Daily attendance check-in/check-out
- **SHIFT** - Shift definitions and timings

**Key Features**:
- Multi-level leave approval workflow
- Automatic leave balance deduction
- Late arrival and early leave tracking
- Shift-based attendance management
- Leave types: Sick, Casual, Earned, Unpaid

**Indexes**:
- `IX_LeaveRequests_EmployeeId`
- `IX_LeaveRequests_Status`
- `IX_LeaveBalances_EmployeeId_Year`
- `IX_AttendanceRecords_EmployeeId_Date` (Unique)
- `IX_AttendanceRecords_ShiftId`

---

### 4. Payroll Service Database

```mermaid
erDiagram
    SALARY_STRUCTURE ||--o{ SALARY_COMPONENT : "contains"
    SALARY_STRUCTURE ||--o{ EMPLOYEE_SALARY_ASSIGNMENT : "assigned_to"
    EMPLOYEE_SALARY_ASSIGNMENT ||--o{ EMPLOYEE_PAYROLL_DETAIL : "used_in"
    PAYROLL_RUN ||--o{ EMPLOYEE_PAYROLL_DETAIL : "generates"
    EMPLOYEE_PAYROLL_DETAIL ||--o{ PAYROLL_LINE_ITEM : "broken_into"
    PAYROLL_RUN ||--o| PAYROLL_SAGA_STATE : "orchestrated_by"
    
    SALARY_STRUCTURE {
        uniqueidentifier Id PK "Primary Key"
        string StructureName "Required, Unique"
        string Description "Optional"
        bool IsActive "Default: true"
        datetime CreatedAt "Auto"
        datetime UpdatedAt "Auto"
        bool IsDeleted "Default: false"
    }
    
    SALARY_COMPONENT {
        uniqueidentifier Id PK "Primary Key"
        uniqueidentifier StructureId FK "Required"
        string ComponentName "Basic, HRA, PF, etc."
        string ComponentType "Earning/Deduction"
        decimal Percentage "0-100"
        decimal FixedAmount "Optional"
        bool IsTaxable "Default: true"
        bool IsStatutory "PF, ESI, TDS"
        datetime CreatedAt "Auto"
        datetime UpdatedAt "Auto"
        bool IsDeleted "Default: false"
    }
    
    EMPLOYEE_SALARY_ASSIGNMENT {
        uniqueidentifier Id PK "Primary Key"
        string EmployeeReference "EmployeeCode"
        uniqueidentifier StructureId FK "Required"
        decimal AnnualCTC "Required"
        date EffectiveFrom "Required"
        date EffectiveTo "Nullable"
        string RevisionReason "Optional"
        bool IsActive "Default: true"
        datetime CreatedAt "Auto"
        datetime UpdatedAt "Auto"
        bool IsDeleted "Default: false"
    }
    
    PAYROLL_RUN {
        uniqueidentifier Id PK "Primary Key"
        string Period "MM-YYYY format"
        string PayGroup "All, Department, etc."
        int Status "Draft, UnderReview, etc."
        decimal TotalGross "Sum of all gross"
        decimal TotalNet "Sum of all net"
        int EmployeeCount "Number of employees"
        uniqueidentifier InitiatedBy FK "User ID"
        uniqueidentifier ApprovedByHR FK "Nullable"
        uniqueidentifier ApprovedByFinance FK "Nullable"
        datetime InitiatedAt "Auto"
        datetime ApprovedByHRAt "Nullable"
        datetime ApprovedByFinanceAt "Nullable"
        datetime DisbursedAt "Nullable"
        datetime CreatedAt "Auto"
        datetime UpdatedAt "Auto"
        bool IsDeleted "Default: false"
    }
    
    EMPLOYEE_PAYROLL_DETAIL {
        uniqueidentifier Id PK "Primary Key"
        uniqueidentifier PayrollRunId FK "Required"
        string EmployeeReference "EmployeeCode"
        uniqueidentifier SalaryAssignmentId FK "Required"
        decimal GrossPay "Before deductions"
        decimal Deductions "PF+ESI+TDS"
        decimal NetPay "Take home"
        int WorkingDays "22 default"
        int LopDays "Loss of Pay days"
        string PayslipUrl "PDF URL"
        datetime CreatedAt "Auto"
        datetime UpdatedAt "Auto"
        bool IsDeleted "Default: false"
    }
    
    PAYROLL_LINE_ITEM {
        uniqueidentifier Id PK "Primary Key"
        uniqueidentifier PayrollDetailId FK "Required"
        string ComponentName "Basic, HRA, etc."
        string ComponentType "Earning/Deduction"
        decimal Amount "Calculated amount"
        datetime CreatedAt "Auto"
        bool IsDeleted "Default: false"
    }
    
    PAYROLL_SAGA_STATE {
        uniqueidentifier CorrelationId PK "Saga Instance ID"
        string CurrentState "Draft, Computing, etc."
        uniqueidentifier PayrollRunId FK "Required"
        string Period "MM-YYYY"
        string PayGroup "All, Department"
        uniqueidentifier InitiatedBy FK "User ID"
        datetime CreatedAt "Auto"
        datetime UpdatedAt "Auto"
        byte[] RowVersion "Concurrency token"
    }
    
    LEAVE_LOP_RECORD {
        uniqueidentifier Id PK "Primary Key"
        string EmployeeReference "EmployeeCode"
        uniqueidentifier LeaveRequestId FK "From Workforce"
        date StartDate "Leave start"
        date EndDate "Leave end"
        decimal LopDays "Days to deduct"
        string Period "MM-YYYY"
        datetime CreatedAt "Auto"
        bool IsDeleted "Default: false"
    }
    
    EMPLOYEE_PAYROLL_SNAPSHOT {
        uniqueidentifier Id PK "Primary Key"
        string EmployeeReference "EmployeeCode"
        string EmployeeCode "Cached"
        string FullName "Cached"
        string Email "Cached"
        string Department "Cached"
        string Designation "Cached"
        bool IsActive "Cached"
        datetime CreatedAt "Auto"
        datetime UpdatedAt "Auto"
        bool IsDeleted "Default: false"
    }
```

**Database**: `HRMS_PayrollDb`

**Entities**:
- **SALARY_STRUCTURE** - Reusable salary templates
- **SALARY_COMPONENT** - Earnings and deductions (Basic, HRA, PF, ESI, TDS, etc.)
- **EMPLOYEE_SALARY_ASSIGNMENT** - Employee-specific salary assignments
- **PAYROLL_RUN** - Monthly payroll execution
- **EMPLOYEE_PAYROLL_DETAIL** - Per-employee payroll breakdown
- **PAYROLL_LINE_ITEM** - Individual salary components per employee
- **PAYROLL_SAGA_STATE** - Saga orchestration state
- **LEAVE_LOP_RECORD** - Loss of Pay tracking
- **EMPLOYEE_PAYROLL_SNAPSHOT** - Cached employee data

**Key Features**:
- Multi-step approval workflow (HR → Finance)
- Saga pattern for distributed transaction orchestration
- LOP (Loss of Pay) integration from Workforce service
- Automated payslip generation
- Statutory compliance (PF, ESI, TDS calculations)

**Indexes**:
- `IX_SalaryStructures_StructureName` (Unique)
- `IX_SalaryComponents_StructureId`
- `IX_EmployeeSalaryAssignments_EmployeeReference`
- `IX_EmployeeSalaryAssignments_StructureId`
- `IX_PayrollRuns_Period` (Unique where not deleted)
- `IX_EmployeePayrollDetails_PayrollRunId`
- `IX_EmployeePayrollDetails_EmployeeReference`
- `IX_PayrollLineItems_PayrollDetailId`
- `IX_LeaveLopRecords_EmployeeReference_Period`

---

### 5. Talent Service Database

```mermaid
erDiagram
    JOB_REQUISITION ||--o{ JOB_POSTING : "fulfills"
    JOB_POSTING ||--o{ CANDIDATE : "attracts"
    CANDIDATE ||--o{ INTERVIEW : "attends"
    CANDIDATE ||--o| OFFER : "receives"
    
    JOB_REQUISITION {
        uniqueidentifier Id PK "Primary Key"
        string Title "Required"
        string Department "Required"
        int PositionsRequired "Required"
        string Justification "Required"
        int Priority "0=Low, 1=Medium, 2=High"
        int Status "0=Pending, 1=Approved, 2=Rejected"
        uniqueidentifier RequestedBy FK "User ID"
        uniqueidentifier ApprovedBy FK "Nullable"
        datetime RequestedAt "Auto"
        datetime ApprovedAt "Nullable"
        datetime CreatedAt "Auto"
        datetime UpdatedAt "Auto"
        bool IsDeleted "Default: false"
    }
    
    JOB_POSTING {
        uniqueidentifier Id PK "Primary Key"
        uniqueidentifier RequisitionId FK "Nullable"
        string Title "Required"
        string Description "Required"
        string Requirements "Required"
        string PreferredSkills "Optional"
        string Department "Required"
        string Location "Required"
        string EmploymentType "Full-time, Part-time, etc."
        decimal MinSalary "Optional"
        decimal MaxSalary "Optional"
        int Status "0=Draft, 1=Open, 2=Closed"
        date ClosingDate "Required"
        datetime CreatedAt "Auto"
        datetime UpdatedAt "Auto"
        bool IsDeleted "Default: false"
    }
    
    CANDIDATE {
        uniqueidentifier Id PK "Primary Key"
        uniqueidentifier JobId FK "Required"
        string FullName "Required"
        string Email UK "Unique per job"
        string Phone "Required"
        string ResumeUrl "Required"
        string CoverLetter "Optional"
        int Stage "Applied, Screened, Interview, etc."
        int Source "0=Direct, 1=Referral, 2=Portal"
        uniqueidentifier OfferId FK "Nullable"
        datetime AppliedAt "Auto"
        datetime CreatedAt "Auto"
        datetime UpdatedAt "Auto"
        bool IsDeleted "Default: false"
    }
    
    INTERVIEW {
        uniqueidentifier Id PK "Primary Key"
        uniqueidentifier CandidateId FK "Required"
        string InterviewType "Technical, HR, Manager"
        datetime ScheduledAt "Required"
        string InterviewerName "Required"
        string InterviewerEmail "Required"
        string MeetingLink "Optional"
        string Feedback "Optional"
        int Rating "1-5"
        int Status "0=Scheduled, 1=Completed, 2=Cancelled"
        datetime CreatedAt "Auto"
        datetime UpdatedAt "Auto"
        bool IsDeleted "Default: false"
    }
    
    OFFER {
        uniqueidentifier Id PK "Primary Key"
        uniqueidentifier CandidateId FK "Required"
        uniqueidentifier JobId FK "Required"
        decimal OfferedCTC "Required"
        date JoiningDate "Required"
        string OfferLetterUrl "PDF URL"
        int Status "0=Pending, 1=Approved, 2=Accepted, 3=Declined"
        datetime SignedAt "Nullable"
        datetime CreatedAt "Auto"
        datetime UpdatedAt "Auto"
        bool IsDeleted "Default: false"
    }
```

**Database**: `HRMS_TalentDb`

**Entities**:
- **JOB_REQUISITION** - Internal hiring requests
- **JOB_POSTING** - Published job openings
- **CANDIDATE** - Job applicants and their pipeline stage
- **INTERVIEW** - Interview scheduling, feedback, and ratings
- **OFFER** - Offer letters and acceptance tracking

**Key Features**:
- Requisition approval workflow
- Candidate pipeline stages: Applied → Screened → Interview → OfferExtended → Hired
- Offer acceptance automatically triggers employee creation
- Interview feedback and rating system
- Multiple candidate sources tracking

**Indexes**:
- `IX_JobRequisitions_Status`
- `IX_JobRequisitions_RequestedBy`
- `IX_JobPostings_RequisitionId`
- `IX_JobPostings_Status`
- `IX_Candidates_JobId`
- `IX_Candidates_Email_JobId` (Unique)
- `IX_Candidates_Stage`
- `IX_Interviews_CandidateId`
- `IX_Offers_CandidateId`
- `IX_Offers_JobId`

---

## 🔗 Cross-Service Integration

### Event-Driven Architecture

The services communicate through **RabbitMQ** using **MassTransit** for event-driven integration:

| Event | Publisher | Consumer(s) | Purpose |
|-------|-----------|-------------|---------|
| `UserRegisteredEvent` | Identity | Employee | Creates employee profile stub |
| `CandidateHiredEvent` | Talent | Employee, Identity | Creates employee record, upgrades role |
| `EmployeeCreatedEvent` | Employee | Workforce, Payroll | Initializes leave balances, payroll snapshot |
| `LeaveApprovedEvent` | Workforce | Payroll | Records LOP days for salary deduction |
| `EmployeeStatusChangedEvent` | Employee | All Services | Syncs employee status changes |

### Logical References

Since this is a microservices architecture:

1. **No Physical Foreign Keys Across Databases**: References like `EmployeeProfile.UserId` pointing to `User.Id` are logical, not enforced by database constraints.

2. **Eventual Consistency**: Data consistency is maintained through integration events rather than ACID transactions.

3. **Reference Fields**:
   - `UserId` - Links to Identity service
   - `EmployeeId` / `EmployeeReference` - Links to Employee service
   - `EmployeeCode` - Human-readable employee identifier

4. **Soft Delete Pattern**: All entities use `IsDeleted` flag to preserve audit trails and maintain referential integrity.

---

## 📝 Common Patterns

### Audit Fields
All entities include:
- `CreatedAt` - Record creation timestamp
- `UpdatedAt` - Last modification timestamp
- `IsDeleted` - Soft delete flag

### Primary Keys
- All entities use `uniqueidentifier` (GUID) as primary keys
- Employee codes follow pattern: `EMP-YYYY-NNNN`

### Status Enums
- **Employee Status**: Active, Probation, NoticePeriod, Suspended, Resigned, Terminated, Alumni
- **Leave Status**: Pending, Approved, Rejected, Cancelled
- **Payroll Status**: Draft, UnderReview, ApprovedByHR, ApprovedByFinance, Disbursed, Cancelled
- **Candidate Stage**: Applied, Screened, Interview, OfferExtended, Hired, OfferDeclined, Rejected

---

## 🛠️ Tools & Technologies

- **Database**: SQL Server 2022
- **ORM**: Entity Framework Core 9
- **Messaging**: RabbitMQ + MassTransit
- **Pattern**: Database-per-Service, Event Sourcing, Saga Pattern