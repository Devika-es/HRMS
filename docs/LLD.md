 # Low-Level Design (LLD) - PeopleCore HRMS

## Table of Contents
1. [Authentication & Authorization](#1-authentication--authorization)
2. [Candidate to Employee Flow](#2-candidate-to-employee-flow)
3. [Leave Management Workflow](#3-leave-management-workflow)
4. [Payroll Processing Saga](#4-payroll-processing-saga)
5. [Attendance Management](#5-attendance-management)
6. [Employee Onboarding](#6-employee-onboarding)
7. [Data Flow Patterns](#7-data-flow-patterns)

---

## 1. Authentication & Authorization

### 1.1 Login Flow (JWT Generation)

```mermaid
sequenceDiagram
    participant User
    participant Angular as Angular App
    participant Gateway as API Gateway
    participant Identity as Identity Service
    participant DB as Identity DB

    User->>Angular: Enter Email & Password
    Angular->>Gateway: POST /api/v1/Auth/login<br/>{email, password}
    Gateway->>Identity: Forward Request
    
    Identity->>DB: SELECT User WHERE Email = ?
    DB-->>Identity: User Record + PasswordHash
    
    alt User Not Found
        Identity-->>Gateway: 401 Unauthorized
        Gateway-->>Angular: Error Response
        Angular-->>User: Invalid Credentials
    else User Found
        Identity->>Identity: BCrypt.Verify(password, hash)
        
        alt Password Invalid
            Identity->>DB: INCREMENT AccessFailedCount
            Identity-->>Gateway: 401 Unauthorized
            Gateway-->>Angular: Error Response
            Angular-->>User: Invalid Credentials
        else Password Valid
            Identity->>Identity: Generate JWT (15 min)<br/>Generate Refresh Token (7 days)
            Identity->>DB: INSERT RefreshToken
            Identity->>DB: RESET AccessFailedCount
            Identity-->>Gateway: 200 OK<br/>{accessToken, refreshToken, user}
            Gateway-->>Angular: Success Response
            Angular->>Angular: Store tokens in memory
            Angular-->>User: Redirect to Dashboard
        end
    end
```

**JWT Structure**:
```json
{
  "header": {
    "alg": "RS256",
    "typ": "JWT"
  },
  "payload": {
    "sub": "user-id",
    "email": "user@example.com",
    "roles": ["Employee", "Manager"],
    "iss": "HRMS.IdentityService",
    "aud": "HRMS.Client",
    "exp": 1234567890,
    "iat": 1234567000
  },
  "signature": "RSA-2048-signed"
}
```

---

### 1.2 Refresh Token Flow

```mermaid
sequenceDiagram
    participant Angular as Angular App
    participant Gateway as API Gateway
    participant Identity as Identity Service
    participant DB as Identity DB

    Note over Angular: Access Token Expired (15 min)
    
    Angular->>Gateway: POST /api/v1/Auth/refresh-token<br/>{refreshToken}
    Gateway->>Identity: Forward Request
    
    Identity->>DB: SELECT RefreshToken WHERE Token = ?
    DB-->>Identity: Token Record
    
    alt Token Not Found or Revoked
        Identity-->>Gateway: 401 Unauthorized
        Gateway-->>Angular: Error Response
        Angular->>Angular: Clear tokens
        Angular->>Angular: Redirect to Login
    else Token Valid but Expired
        Identity-->>Gateway: 401 Unauthorized
        Gateway-->>Angular: Error Response
        Angular->>Angular: Redirect to Login
    else Token Valid
        Identity->>Identity: Check for Reuse Detection
        
        alt Token Already Used (Replay Attack)
            Identity->>DB: REVOKE all user tokens
            Identity-->>Gateway: 401 Unauthorized
            Gateway-->>Angular: Security Alert
            Angular->>Angular: Force Logout
        else First Use
            Identity->>Identity: Generate New JWT<br/>Generate New Refresh Token
            Identity->>DB: REVOKE old token
            Identity->>DB: INSERT new token
            Identity-->>Gateway: 200 OK<br/>{accessToken, refreshToken}
            Gateway-->>Angular: Success Response
            Angular->>Angular: Update tokens in memory
        end
    end
```

---

### 1.3 Authorization Flow

```mermaid
flowchart TD
    Request[Incoming Request] --> Gateway[API Gateway]
    Gateway --> ValidateJWT{JWT Valid?}
    
    ValidateJWT -->|No| Reject401[401 Unauthorized]
    ValidateJWT -->|Yes| ExtractRoles[Extract User Roles]
    
    ExtractRoles --> CheckRoute{Route Requires<br/>Specific Role?}
    CheckRoute -->|No| Forward[Forward to Service]
    CheckRoute -->|Yes| HasRole{User Has<br/>Required Role?}
    
    HasRole -->|No| Reject403[403 Forbidden]
    HasRole -->|Yes| Forward
    
    Forward --> Service[Microservice]
    Service --> MethodAuth{Method Requires<br/>Authorization?}
    
    MethodAuth -->|No| Execute[Execute Logic]
    MethodAuth -->|Yes| CheckPermission{Has Permission?}
    
    CheckPermission -->|No| Reject403B[403 Forbidden]
    CheckPermission -->|Yes| Execute
    
    Execute --> Response[Return Response]
```

**Role Hierarchy**:
```
SystemAdmin (Full Access)
├── Manager (Employee + Approvals)
├── PayrollAdmin (Payroll Operations)
├── RecruitmentManager (Hiring Operations)
├── Employee (Self-Service)
└── Candidate (Job Applications)
```

---

## 2. Candidate to Employee Flow

### 2.1 Complete Hiring Workflow

```mermaid
sequenceDiagram
    participant Candidate
    participant Talent as Talent Service
    participant RMQ as RabbitMQ
    participant Employee as Employee Service
    participant Identity as Identity Service
    participant EmpDB as Employee DB
    participant IdDB as Identity DB

    Note over Candidate,Talent: Phase 1: Application
    Candidate->>Talent: Apply for Job
    Talent->>Talent: Create Candidate Record<br/>Stage: Applied

    Note over Talent: Phase 2: Interview Process
    Talent->>Talent: Update Stage: Screened
    Talent->>Talent: Schedule Interview
    Talent->>Talent: Update Stage: Interview

    Note over Talent: Phase 3: Offer Creation
    Talent->>Talent: Create Offer Letter<br/>Status: Pending
    Talent->>Talent: Update Stage: OfferExtended

    Note over Candidate,Talent: Phase 4: Offer Acceptance
    Candidate->>Talent: Accept Offer
    Talent->>Talent: Update Offer Status: Accepted
    Talent->>Talent: Update Candidate Stage: Hired
    
    Note over Talent,RMQ: Phase 5: Event Publishing
    Talent->>RMQ: Publish CandidateHiredEvent<br/>{candidateId, firstName, lastName,<br/>email, department, designation,<br/>offeredCTC, joiningDate}
    
    Note over RMQ,Employee: Phase 6: Employee Creation
    RMQ->>Employee: Deliver Event
    Employee->>EmpDB: Check if employee exists
    
    alt Employee Already Exists
        Employee->>Employee: Skip creation
    else New Employee
        Employee->>EmpDB: Generate EmployeeCode<br/>(EMP-YYYY-NNNN)
        Employee->>EmpDB: INSERT EmployeeProfile<br/>SourceType: CandidateHire<br/>Status: Active
        Employee->>RMQ: Publish EmployeeCreatedEvent
    end
    
    Note over RMQ,Identity: Phase 7: Role Upgrade
    RMQ->>Identity: Deliver Event
    Identity->>IdDB: SELECT User WHERE Email = ?
    Identity->>IdDB: REMOVE Role: Candidate
    Identity->>IdDB: ADD Role: Employee
    Identity->>Identity: User can now access<br/>Employee features
```

---

### 2.2 Offer Acceptance Logic

```mermaid
flowchart TD
    Start[Candidate Clicks Accept] --> Validate{Offer Valid?}
    
    Validate -->|No| Error[Return Error]
    Validate -->|Yes| UpdateOffer[Update Offer Status: Accepted<br/>Set SignedAt: Now]
    
    UpdateOffer --> UpdateCandidate[Update Candidate Stage: Hired]
    UpdateCandidate --> SplitName[Split FullName into<br/>FirstName, LastName]
    
    SplitName --> PrepareEvent[Prepare CandidateHiredEvent]
    PrepareEvent --> PublishEvent[Publish to RabbitMQ]
    
    PublishEvent --> Success[Return Success Message:<br/>'Offer accepted. You have been<br/>onboarded as an employee!']
```

---

## 3. Leave Management Workflow

### 3.1 Leave Application Flow

```mermaid
sequenceDiagram
    participant Employee
    participant Angular as Angular App
    participant Gateway as API Gateway
    participant Workforce as Workforce Service
    participant DB as Workforce DB

    Employee->>Angular: Fill Leave Application Form<br/>(Type, Start Date, End Date, Reason)
    Angular->>Angular: Calculate Days
    Angular->>Gateway: POST /api/v1/Leave/apply
    Gateway->>Workforce: Forward Request
    
    Workforce->>DB: SELECT LeaveBalance<br/>WHERE EmployeeId = ? AND LeaveType = ?
    DB-->>Workforce: Balance Record
    
    Workforce->>Workforce: Check if sufficient balance
    
    alt Insufficient Balance (except Unpaid)
        Workforce-->>Gateway: 400 Bad Request<br/>'Insufficient leave balance'
        Gateway-->>Angular: Error Response
        Angular-->>Employee: Show Error Message
    else Sufficient Balance
        Workforce->>DB: INSERT LeaveRequest<br/>Status: Pending
        Workforce-->>Gateway: 201 Created
        Gateway-->>Angular: Success Response
        Angular-->>Employee: 'Leave application submitted'
    end
```

---

### 3.2 Leave Approval Flow with LOP Integration

```mermaid
sequenceDiagram
    participant Manager
    participant Gateway as API Gateway
    participant Workforce as Workforce Service
    participant WfDB as Workforce DB
    participant RMQ as RabbitMQ
    participant Payroll as Payroll Service
    participant PayDB as Payroll DB

    Manager->>Gateway: PATCH /api/v1/Leave/requests/{id}/approve
    Gateway->>Workforce: Forward Request
    
    Workforce->>WfDB: SELECT LeaveRequest WHERE Id = ?
    WfDB-->>Workforce: Leave Request
    
    Workforce->>Workforce: Validate:<br/>- Status is Pending<br/>- Manager not approving own leave
    
    alt Validation Failed
        Workforce-->>Gateway: 400 Bad Request
        Gateway-->>Manager: Error Response
    else Validation Passed
        Workforce->>WfDB: UPDATE LeaveRequest<br/>SET Status = Approved,<br/>ApprovedBy = ManagerId,<br/>ApprovedAt = Now
        
        Workforce->>WfDB: UPDATE LeaveBalance<br/>DECREMENT AvailableDays<br/>INCREMENT UsedDays
        
        Workforce->>Workforce: Check if Unpaid Leave
        
        alt Is Unpaid Leave
            Workforce->>RMQ: Publish LeaveApprovedEvent<br/>{leaveRequestId, employeeId,<br/>startDate, endDate,<br/>leaveType, isUnpaid: true}
            
            RMQ->>Payroll: Deliver Event
            Payroll->>PayDB: INSERT LeaveLopRecord<br/>{employeeReference, leaveRequestId,<br/>startDate, endDate, lopDays,<br/>period: 'MM-YYYY'}
            
            Note over Payroll: LOP days will be deducted<br/>in next payroll run
        else Paid Leave
            Workforce->>RMQ: Publish LeaveApprovedEvent<br/>{..., isUnpaid: false}
            Note over Payroll: No payroll impact
        end
        
        Workforce-->>Gateway: 200 OK
        Gateway-->>Manager: Success Response
    end
```

---

### 3.3 Leave Balance Calculation

```mermaid
flowchart TD
    Start[Employee Created Event] --> Initialize[Initialize Leave Balances]
    
    Initialize --> Sick[Sick Leave: 10 days]
    Initialize --> Casual[Casual Leave: 12 days]
    Initialize --> Earned[Earned Leave: 15 days]
    Initialize --> Unpaid[Unpaid Leave: Unlimited]
    
    Sick & Casual & Earned & Unpaid --> Save[Save to Database]
    
    Save --> YearEnd{Year End?}
    YearEnd -->|Yes| Carryover[Carry Over Unused<br/>Earned Leave<br/>(Max 15 days)]
    YearEnd -->|No| Monitor[Monitor Usage]
    
    Carryover --> Reset[Reset Sick & Casual<br/>to Full Balance]
    Reset --> Monitor
    
    Monitor --> LeaveApplied{Leave Applied?}
    LeaveApplied -->|Yes| Deduct[Deduct from Balance]
    LeaveApplied -->|No| Monitor
    
    Deduct --> Monitor
```

---

## 4. Payroll Processing Saga

### 4.1 Complete Payroll Saga State Machine

```mermaid
stateDiagram-v2
    [*] --> Draft: InitiatePayrollRun
    
    Draft --> Computing: StartComputation
    Computing --> UnderReview: ComputationCompleted
    Computing --> Failed: ComputationFailed
    
    UnderReview --> ApprovedByHR: HR Approves
    UnderReview --> Draft: HR Rejects
    
    ApprovedByHR --> ApprovedByFinance: Finance Approves
    ApprovedByHR --> UnderReview: Finance Rejects
    
    ApprovedByFinance --> GeneratingPayslips: GeneratePayslips
    GeneratingPayslips --> Disbursing: PayslipsGenerated
    Disbursing --> Completed: PayrollDisbursed
    
    Failed --> Cancelled: CompensationComplete
    Cancelled --> [*]
    Completed --> [*]
```

---

### 4.2 Detailed Payroll Workflow

```mermaid
sequenceDiagram
    participant Admin as Payroll Admin
    participant Gateway as API Gateway
    participant Payroll as Payroll Service
    participant Saga as Payroll Saga
    participant DB as Payroll DB
    participant RMQ as RabbitMQ

    Note over Admin,Payroll: Step 1: Initiate Payroll Run
    Admin->>Gateway: POST /api/v1/payroll/runs<br/>{period: '05-2026', payGroup: 'All'}
    Gateway->>Payroll: Forward Request
    Payroll->>DB: INSERT PayrollRun<br/>Status: Draft
    Payroll->>RMQ: Publish InitiatePayrollRunCommand<br/>{correlationId, period, payGroup}
    Payroll-->>Gateway: 201 Created
    Gateway-->>Admin: Payroll Run Created
    
    Note over Saga,DB: Step 2: Saga Starts
    RMQ->>Saga: Deliver Command
    Saga->>DB: INSERT PayrollSagaState<br/>CurrentState: Draft
    Saga->>RMQ: Publish StartPayrollComputationCommand
    
    Note over Payroll: Step 3: Compute Salaries (Background)
    RMQ->>Payroll: Deliver Command
    Payroll->>DB: SELECT all active employees<br/>with salary assignments
    
    loop For Each Employee
        Payroll->>Payroll: Calculate:<br/>- Gross Pay (CTC/12)<br/>- Basic (40% of Gross)<br/>- HRA, Conveyance, etc.<br/>- PF (12% of Basic)<br/>- ESI (0.75% of Gross)<br/>- TDS (estimated)<br/>- LOP Deduction<br/>- Net Pay
        Payroll->>DB: INSERT EmployeePayrollDetail
        Payroll->>DB: INSERT PayrollLineItems
    end
    
    Payroll->>DB: UPDATE PayrollRun<br/>SET TotalGross, TotalNet, EmployeeCount
    Payroll->>RMQ: Publish PayrollComputationCompletedEvent
    
    Note over Saga: Step 4: Move to UnderReview
    RMQ->>Saga: Deliver Event
    Saga->>DB: UPDATE PayrollSagaState<br/>CurrentState: UnderReview
    Saga->>DB: UPDATE PayrollRun<br/>Status: UnderReview
    
    Note over Admin,Payroll: Step 5: HR Approval
    Admin->>Gateway: PATCH /api/v1/payroll/runs/{id}/approve-hr
    Gateway->>Payroll: Forward Request
    Payroll->>RMQ: Publish ApprovePayrollByHRCommand
    
    RMQ->>Saga: Deliver Command
    Saga->>DB: UPDATE PayrollSagaState<br/>CurrentState: ApprovedByHR
    Saga->>DB: UPDATE PayrollRun<br/>Status: ApprovedByHR,<br/>ApprovedByHR: ManagerId,<br/>ApprovedByHRAt: Now
    
    Note over Admin,Payroll: Step 6: Finance Approval
    Admin->>Gateway: PATCH /api/v1/payroll/runs/{id}/approve-finance
    Gateway->>Payroll: Forward Request
    Payroll->>RMQ: Publish ApprovePayrollByFinanceCommand
    
    RMQ->>Saga: Deliver Command
    Saga->>DB: UPDATE PayrollSagaState<br/>CurrentState: ApprovedByFinance
    Saga->>DB: UPDATE PayrollRun<br/>Status: ApprovedByFinance
    Saga->>RMQ: Publish GeneratePayslipsCommand
    
    Note over Payroll: Step 7: Generate Payslips
    RMQ->>Payroll: Deliver Command
    
    loop For Each Employee
        Payroll->>Payroll: Generate PDF Payslip<br/>(Placeholder URL)
        Payroll->>DB: UPDATE EmployeePayrollDetail<br/>SET PayslipUrl
    end
    
    Payroll->>RMQ: Publish PayslipsGeneratedEvent
    
    Note over Saga: Step 8: Disburse & Lock
    RMQ->>Saga: Deliver Event
    Saga->>RMQ: Publish DisbursePayrollCommand
    
    RMQ->>Payroll: Deliver Command
    Payroll->>DB: UPDATE PayrollRun<br/>Status: Disbursed,<br/>DisbursedAt: Now
    Payroll->>RMQ: Publish PayrollDisbursedEvent
    
    Note over Saga: Step 9: Saga Completes
    RMQ->>Saga: Deliver Event
    Saga->>DB: UPDATE PayrollSagaState<br/>CurrentState: Completed
    Saga->>Saga: Saga Finalized (Immutable)
```

---

### 4.3 Salary Calculation Logic

```mermaid
flowchart TD
    Start[Start Calculation] --> GetCTC[Get Annual CTC]
    GetCTC --> CalcGross[Gross = CTC / 12]
    
    CalcGross --> CheckLOP{Has LOP Days?}
    CheckLOP -->|Yes| DeductLOP[Gross = Gross - <br/>Gross * LOP Days / 22]
    CheckLOP -->|No| CalcBasic[Basic = 40% of Gross]
    DeductLOP --> CalcBasic
    
    CalcBasic --> CalcHRA[HRA = 20% of Gross]
    CalcHRA --> CalcConv[Conveyance = 10% of Gross]
    CalcConv --> CalcMed[Medical = 5% of Gross]
    CalcMed --> CalcSpec[Special = Remaining]
    
    CalcSpec --> CalcPF[PF Employee = 12% of Basic]
    CalcPF --> CalcESI[ESI Employee = 0.75% of Gross]
    CalcESI --> CalcTDS[TDS = Estimated from<br/>Annualized Gross]
    
    CalcTDS --> CalcNet[Net Pay = Gross - <br/>PF + ESI + TDS]
    CalcNet --> SaveDetails[Save to Database]
    
    SaveDetails --> End[End]
```

---

## 5. Attendance Management

### 5.1 Punch In/Out Flow

```mermaid
sequenceDiagram
    participant Employee
    participant Angular as Angular App
    participant Gateway as API Gateway
    participant Workforce as Workforce Service
    participant DB as Workforce DB
    participant RMQ as RabbitMQ

    Note over Employee,Workforce: Morning: Punch In
    Employee->>Angular: Click 'Punch In'
    Angular->>Gateway: POST /api/v1/Attendance/punch-in
    Gateway->>Workforce: Forward Request
    
    Workforce->>DB: Check if already punched in today
    
    alt Already Punched In
        Workforce-->>Gateway: 400 Bad Request
        Gateway-->>Angular: Error Response
        Angular-->>Employee: 'Already punched in'
    else Not Punched In
        Workforce->>Workforce: Get Current Time
        Workforce->>Workforce: Check if Late<br/>(After 9:30 AM)
        Workforce->>DB: INSERT AttendanceRecord<br/>{employeeId, date, checkInTime,<br/>isLate}
        Workforce->>RMQ: Publish AttendanceMarkedEvent
        Workforce-->>Gateway: 201 Created
        Gateway-->>Angular: Success Response
        Angular-->>Employee: 'Punched in successfully'
    end
    
    Note over Employee,Workforce: Evening: Punch Out
    Employee->>Angular: Click 'Punch Out'
    Angular->>Gateway: POST /api/v1/Attendance/punch-out
    Gateway->>Workforce: Forward Request
    
    Workforce->>DB: SELECT AttendanceRecord<br/>WHERE EmployeeId = ? AND Date = Today
    
    alt No Punch In Record
        Workforce-->>Gateway: 400 Bad Request
        Gateway-->>Angular: Error Response
        Angular-->>Employee: 'No punch in record'
    else Already Punched Out
        Workforce-->>Gateway: 400 Bad Request
        Gateway-->>Angular: Error Response
        Angular-->>Employee: 'Already punched out'
    else Valid Punch Out
        Workforce->>Workforce: Get Current Time
        Workforce->>Workforce: Calculate Work Hours
        Workforce->>Workforce: Check if Early Leave<br/>(Before 6:00 PM)
        Workforce->>DB: UPDATE AttendanceRecord<br/>SET CheckOutTime, WorkHours,<br/>IsEarlyLeave
        Workforce-->>Gateway: 200 OK
        Gateway-->>Angular: Success Response
        Angular-->>Employee: 'Punched out successfully'
    end
```

---

## 6. Employee Onboarding

### 6.1 Complete Onboarding Flow

```mermaid
flowchart TD
    Start[New Employee Created] --> Source{Source Type?}
    
    Source -->|DirectHire| Manual[Manual Entry by Admin]
    Source -->|CandidateHire| Hired[From Recruitment]
    Source -->|ManualEntry| Sync[User Sync]
    
    Manual & Hired & Sync --> CreateProfile[Create Employee Profile<br/>Status: Active]
    
    CreateProfile --> PublishEvent[Publish EmployeeCreatedEvent]
    
    PublishEvent --> InitLeave[Workforce Service:<br/>Initialize Leave Balances]
    PublishEvent --> InitPayroll[Payroll Service:<br/>Create Payroll Snapshot]
    
    InitLeave --> LeaveBalance[Create Leave Balance Records:<br/>- Sick: 10 days<br/>- Casual: 12 days<br/>- Earned: 15 days<br/>- Unpaid: Unlimited]
    
    InitPayroll --> PayrollSnapshot[Create Employee Snapshot:<br/>- EmployeeCode<br/>- FullName<br/>- Email<br/>- Department<br/>- Designation]
    
    LeaveBalance & PayrollSnapshot --> AssignManager[Assign Reporting Manager]
    
    AssignManager --> Documents[Upload Documents:<br/>- ID Proof<br/>- Address Proof<br/>- Certificates]
    
    Documents --> Emergency[Add Emergency Contacts]
    
    Emergency --> Complete[Onboarding Complete<br/>IsOnboardingComplete: true]
    
    Complete --> End[Employee Ready]
```

---

## 7. Data Flow Patterns

### 7.1 Event-Driven Data Synchronization

```mermaid
flowchart LR
    subgraph Identity["Identity Service"]
        UserDB[(User Data)]
    end
    
    subgraph Employee["Employee Service"]
        EmpDB[(Employee Data)]
    end
    
    subgraph Workforce["Workforce Service"]
        WfDB[(Leave & Attendance)]
    end
    
    subgraph Payroll["Payroll Service"]
        PayDB[(Salary & Payroll)]
    end
    
    subgraph Talent["Talent Service"]
        TalDB[(Candidates & Jobs)]
    end
    
    Identity -->|UserRegisteredEvent| Employee
    Talent -->|CandidateHiredEvent| Employee
    Talent -->|CandidateHiredEvent| Identity
    Employee -->|EmployeeCreatedEvent| Workforce
    Employee -->|EmployeeCreatedEvent| Payroll
    Workforce -->|LeaveApprovedEvent| Payroll
    Employee -->|EmployeeStatusChangedEvent| Workforce
    Employee -->|EmployeeStatusChangedEvent| Payroll
    Employee -->|EmployeeStatusChangedEvent| Talent
```

---

### 7.2 Request-Response Pattern

```mermaid
sequenceDiagram
    participant Client
    participant Gateway
    participant Service
    participant DB

    Client->>Gateway: HTTP Request + JWT
    Gateway->>Gateway: Validate JWT
    Gateway->>Gateway: Check Rate Limit
    Gateway->>Gateway: Route to Service
    Gateway->>Service: Forward Request
    Service->>Service: Validate Input
    Service->>Service: Check Authorization
    Service->>DB: Query/Update
    DB-->>Service: Result
    Service->>Service: Map to DTO
    Service-->>Gateway: HTTP Response
    Gateway-->>Client: HTTP Response
```

---

### 7.3 Error Handling Pattern

```mermaid
flowchart TD
    Request[Incoming Request] --> Validate{Valid Input?}
    
    Validate -->|No| Return400[400 Bad Request]
    Validate -->|Yes| Auth{Authorized?}
    
    Auth -->|No| Return403[403 Forbidden]
    Auth -->|Yes| Process[Process Request]
    
    Process --> DBOp{Database<br/>Operation}
    
    DBOp -->|Success| Success[200 OK / 201 Created]
    DBOp -->|Not Found| Return404[404 Not Found]
    DBOp -->|Conflict| Return409[409 Conflict]
    DBOp -->|Error| Log[Log Error]
    
    Log --> Return500[500 Internal Server Error]
    
    Return400 & Return403 & Return404 & Return409 & Return500 --> Response[Return Error Response<br/>{success: false,<br/>message: 'Error description',<br/>errors: [...]}]
    
    Success --> Response2[Return Success Response<br/>{success: true,<br/>message: 'Success',<br/>data: {...}}]
```

---

## 8. Performance Optimizations

### 8.1 Database Query Optimization
- **Indexes**: All foreign keys and frequently queried columns
- **Pagination**: Default page size of 10, max 100
- **Soft Delete Filter**: Global query filter on `IsDeleted = false`
- **Connection Pooling**: Min 5, Max 100 connections

### 8.2 Caching Strategy
- **Reference Data**: Roles, leave types (5-minute cache)
- **User Sessions**: Redis cache (15-minute TTL)
- **Employee Lookup**: In-memory cache with event invalidation

### 8.3 Async Processing
- **Payroll Computation**: Background job (8-10 seconds for 100 employees)
- **Payslip Generation**: Async with progress tracking
- **Email Notifications**: Queue-based processing

---

## 9. Testing Strategy

### 9.1 Unit Tests
- **Coverage Target**: 80%
- **Framework**: NUnit
- **Mocking**: Moq
- **Test Patterns**: AAA (Arrange, Act, Assert)

### 9.2 Integration Tests
- **Database**: In-memory SQLite
- **Message Broker**: In-memory MassTransit
- **API Tests**: WebApplicationFactory

### 9.3 End-to-End Tests
- **Framework**: Playwright (planned)
- **Scenarios**: Critical user journeys
- **Environment**: Staging

---

## 10. Deployment Considerations

### 10.1 Service Startup Order
1. RabbitMQ
2. SQL Server
3. Identity Service (other services depend on JWT validation)
4. Employee, Workforce, Payroll, Talent (parallel)
5. API Gateway
6. Frontend

### 10.2 Health Checks
- Database connectivity
- RabbitMQ connectivity
- Dependent service availability

### 10.3 Graceful Shutdown
- Complete in-flight requests
- Close database connections
- Disconnect from message broker
- Timeout: 30 seconds