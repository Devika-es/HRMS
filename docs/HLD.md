# High-Level Design (HLD) - PeopleCore HRMS

## Table of Contents
1. [System Overview](#1-system-overview)
2. [Architecture Diagram](#2-architecture-diagram)
3. [Technology Stack](#3-technology-stack)
4. [Microservices Overview](#4-microservices-overview)
5. [Communication Patterns](#5-communication-patterns)
6. [Security Architecture](#6-security-architecture)
7. [Data Management](#7-data-management)
8. [Deployment Architecture](#8-deployment-architecture)

---

## 1. System Overview

**PeopleCore HRMS** is a comprehensive Human Resource Management System built on a microservices architecture. It manages the complete employee lifecycle from recruitment to offboarding, including attendance, leave management, and payroll processing.

### Key Characteristics
- **Architecture**: Microservices with API Gateway pattern
- **Frontend**: Single Page Application (SPA)
- **Backend**: Independent, loosely-coupled services
- **Communication**: Synchronous (REST) + Asynchronous (Event-driven)
- **Data**: Database-per-service pattern
- **Scalability**: Horizontal scaling capability
- **Resilience**: Fault isolation and graceful degradation

---

## 2. Architecture Diagram

### 2.1 System Context Diagram

```mermaid
flowchart TB
    subgraph External["External Actors"]
        Emp([👤 Employee])
        Cand([👤 Candidate])
        Mgr([👤 Manager])
        HR([👤 HR/Payroll Admin])
        Rec([👤 Recruitment Manager])
        Admin([👤 System Admin])
    end

    subgraph HRMS["PeopleCore HRMS System"]
        UI[🌐 Angular 21 Frontend<br/>Port: 4200]
        Gateway[🚪 Ocelot API Gateway<br/>Port: 5053]
        
        subgraph Services["Microservices Layer"]
            Identity[🔐 Identity Service<br/>Port: 5001]
            Employee[👥 Employee Service<br/>Port: 5100]
            Workforce[📅 Workforce Service<br/>Port: 5003]
            Payroll[💰 Payroll Service<br/>Port: 5088]
            Talent[🎯 Talent Service<br/>Port: 5112]
        end
        
        subgraph Data["Data Layer"]
            IdDB[(🗄️ Identity DB)]
            EmpDB[(🗄️ Employee DB)]
            WfDB[(🗄️ Workforce DB)]
            PayDB[(🗄️ Payroll DB)]
            TalDB[(🗄️ Talent DB)]
        end
        
        Broker[📨 RabbitMQ<br/>Message Broker<br/>Ports: 5672, 15672]
    end

    %% User Interactions
    Emp & Cand & Mgr & HR & Rec & Admin -->|HTTPS| UI
    UI -->|REST API| Gateway
    
    %% Gateway Routing
    Gateway -->|/api/v1/Auth/**| Identity
    Gateway -->|/api/v1/employees/**| Employee
    Gateway -->|/api/v1/Leave/**| Workforce
    Gateway -->|/api/v1/payroll/**| Payroll
    Gateway -->|/api/v1/recruitment/**| Talent
    
    %% Service to Database
    Identity -.->|EF Core| IdDB
    Employee -.->|EF Core| EmpDB
    Workforce -.->|EF Core| WfDB
    Payroll -.->|EF Core| PayDB
    Talent -.->|EF Core| TalDB
    
    %% Event-Driven Communication
    Identity <-->|Events| Broker
    Employee <-->|Events| Broker
    Workforce <-->|Events| Broker
    Payroll <-->|Events| Broker
    Talent <-->|Events| Broker

    style HRMS fill:#e1f5ff
    style Services fill:#fff4e1
    style Data fill:#f0f0f0
```

### 2.2 Component Interaction Diagram

```mermaid
flowchart LR
    subgraph Frontend["Frontend Layer"]
        Angular[Angular 21 SPA<br/>- TypeScript 5.9<br/>- Angular Material<br/>- RxJS 7.8]
    end
    
    subgraph Gateway["API Gateway Layer"]
        Ocelot[Ocelot Gateway<br/>- Route Aggregation<br/>- JWT Validation<br/>- Rate Limiting]
    end
    
    subgraph Backend["Backend Services"]
        direction TB
        Identity[Identity Service<br/>- Authentication<br/>- Authorization<br/>- User Management]
        Employee[Employee Service<br/>- Employee CRUD<br/>- Org Hierarchy<br/>- Documents]
        Workforce[Workforce Service<br/>- Leave Management<br/>- Attendance<br/>- Shifts]
        Payroll[Payroll Service<br/>- Salary Structure<br/>- Payroll Processing<br/>- Saga Orchestration]
        Talent[Talent Service<br/>- Recruitment<br/>- Job Postings<br/>- Candidate Pipeline]
    end
    
    subgraph Infrastructure["Infrastructure Layer"]
        RabbitMQ[RabbitMQ<br/>Message Broker]
        SQLServer[SQL Server 2022<br/>5 Databases]
    end
    
    Angular -->|HTTPS/JSON| Ocelot
    Ocelot -->|HTTP| Identity & Employee & Workforce & Payroll & Talent
    Identity & Employee & Workforce & Payroll & Talent -->|MassTransit| RabbitMQ
    Identity & Employee & Workforce & Payroll & Talent -.->|EF Core| SQLServer
```

---

## 3. Technology Stack

### 3.1 Frontend Stack
| Component | Technology | Version |
|-----------|-----------|---------|
| Framework | Angular | 21 |
| Language | TypeScript | 5.9 |
| UI Library | Angular Material | Latest |
| State Management | Angular Signals | Built-in |
| HTTP Client | Angular HttpClient | Built-in |
| Reactive Programming | RxJS | 7.8 |

### 3.2 Backend Stack
| Component | Technology | Version |
|-----------|-----------|---------|
| Runtime | .NET | 10 |
| Framework | ASP.NET Core | 10 |
| ORM | Entity Framework Core | 9 |
| API Gateway | Ocelot | Latest |
| CQRS | MediatR | Latest |
| Messaging | MassTransit | Latest |
| Message Broker | RabbitMQ | 3.13 |
| Authentication | JWT (RSA-2048) | - |
| Password Hashing | BCrypt | Work Factor 12 |

### 3.3 Database & Infrastructure
| Component | Technology | Version |
|-----------|-----------|---------|
| Database | SQL Server | 2022 |
| Containerization | Docker | Latest |
| Version Control | Git | - |

---

## 4. Microservices Overview

### 4.1 Identity Service (Port: 5001)
**Responsibility**: Authentication, Authorization, User Management

**Key Features**:
- JWT-based authentication with RSA-2048 signing
- Refresh token rotation with reuse detection
- Role-based access control (RBAC)
- Account lockout after failed attempts
- Multi-factor authentication support

**Database**: `HRMS_IdentityDb`

**Events Published**:
- `UserRegisteredEvent`

**Events Consumed**:
- `CandidateHiredEvent` (upgrades Candidate → Employee role)

---

### 4.2 Employee Service (Port: 5100)
**Responsibility**: Employee Master Data Management

**Key Features**:
- Employee CRUD operations
- Organizational hierarchy management
- Document management (ID proof, certificates)
- Employment history audit trail
- Emergency contact management

**Database**: `HRMS_EmployeeDb`

**Events Published**:
- `EmployeeCreatedEvent`
- `EmployeeStatusChangedEvent`

**Events Consumed**:
- `UserRegisteredEvent` (creates employee stub)
- `CandidateHiredEvent` (creates employee from candidate)

---

### 4.3 Workforce Service (Port: 5003)
**Responsibility**: Leave & Attendance Management

**Key Features**:
- Leave application and approval workflow
- Leave balance tracking (Sick, Casual, Earned, Unpaid)
- Attendance check-in/check-out
- Shift management
- Late arrival and early leave tracking

**Database**: `HRMS_WorkforceDb`

**Events Published**:
- `LeaveApprovedEvent`
- `AttendanceMarkedEvent`

**Events Consumed**:
- `EmployeeCreatedEvent` (initializes leave balances)

---

### 4.4 Payroll Service (Port: 5088)
**Responsibility**: Payroll Processing & Salary Management

**Key Features**:
- Salary structure and component management
- Employee salary assignments
- Multi-step payroll approval (HR → Finance)
- Saga pattern for distributed transactions
- LOP (Loss of Pay) deduction
- Payslip generation

**Database**: `HRMS_PayrollDb`

**Events Published**:
- `PayrollProcessedEvent`

**Events Consumed**:
- `EmployeeCreatedEvent` (creates payroll snapshot)
- `LeaveApprovedEvent` (records LOP days)

---

### 4.5 Talent Service (Port: 5112)
**Responsibility**: Recruitment & Hiring

**Key Features**:
- Job requisition management
- Job posting and applications
- Candidate pipeline (Applied → Screened → Interview → Hired)
- Interview scheduling and feedback
- Offer letter generation and acceptance

**Database**: `HRMS_TalentDb`

**Events Published**:
- `CandidateHiredEvent`

**Events Consumed**:
- `EmployeeStatusChangedEvent`

---

## 5. Communication Patterns

### 5.1 Synchronous Communication (REST)

```mermaid
sequenceDiagram
    participant Client as Angular App
    participant Gateway as API Gateway
    participant Service as Microservice
    participant DB as Database

    Client->>Gateway: HTTP Request (JWT Token)
    Gateway->>Gateway: Validate JWT
    Gateway->>Service: Forward Request
    Service->>DB: Query/Update
    DB-->>Service: Result
    Service-->>Gateway: Response
    Gateway-->>Client: HTTP Response
```

**Characteristics**:
- Request-Response pattern
- JWT authentication on every request
- Timeout: 30 seconds
- Retry: 3 attempts with exponential backoff

---

### 5.2 Asynchronous Communication (Events)

```mermaid
sequenceDiagram
    participant Service1 as Publisher Service
    participant RabbitMQ as Message Broker
    participant Service2 as Consumer Service
    participant DB as Database

    Service1->>Service1: Business Logic
    Service1->>RabbitMQ: Publish Event
    Note over RabbitMQ: Durable Queue<br/>Persistent Messages
    RabbitMQ->>Service2: Deliver Event
    Service2->>DB: Process Event
    Service2-->>RabbitMQ: Acknowledge
```

**Characteristics**:
- Publish-Subscribe pattern
- Durable queues (messages survive restarts)
- At-least-once delivery guarantee
- Automatic retry with exponential backoff
- Dead letter queue for failed messages

---

### 5.3 Integration Events

| Event | Publisher | Consumer(s) | Purpose |
|-------|-----------|-------------|---------|
| `UserRegisteredEvent` | Identity | Employee | Create employee profile stub |
| `CandidateHiredEvent` | Talent | Employee, Identity | Create employee, upgrade role |
| `EmployeeCreatedEvent` | Employee | Workforce, Payroll | Initialize leave balances, payroll snapshot |
| `LeaveApprovedEvent` | Workforce | Payroll | Record LOP days for deduction |
| `AttendanceMarkedEvent` | Workforce | Payroll | Attendance data for payroll |
| `EmployeeStatusChangedEvent` | Employee | All Services | Sync employee status |
| `PayrollProcessedEvent` | Payroll | - | Notification event |

---

## 6. Security Architecture

### 6.1 Authentication Flow

```mermaid
sequenceDiagram
    participant User
    participant Frontend
    participant Gateway
    participant Identity
    participant DB

    User->>Frontend: Enter Credentials
    Frontend->>Gateway: POST /api/v1/Auth/login
    Gateway->>Identity: Forward Request
    Identity->>DB: Verify User
    DB-->>Identity: User + Hash
    Identity->>Identity: BCrypt Verify
    Identity->>Identity: Generate JWT + Refresh Token
    Identity->>DB: Save Refresh Token
    Identity-->>Gateway: Return Tokens
    Gateway-->>Frontend: 200 OK + Tokens
    Frontend->>Frontend: Store in Memory
```

### 6.2 Security Features

**Authentication**:
- JWT with RSA-2048 asymmetric signing
- Access token lifetime: 15 minutes
- Refresh token lifetime: 7 days
- Refresh token rotation (old token revoked)
- Reuse detection (all sessions killed on replay)

**Authorization**:
- Role-based access control (RBAC)
- 6 roles: SystemAdmin, Manager, PayrollAdmin, RecruitmentManager, Employee, Candidate
- Route-level authorization in API Gateway
- Method-level authorization in services

**Password Security**:
- BCrypt hashing (work factor 12)
- Minimum 8 characters, complexity requirements
- Account lockout after 5 failed attempts (15-minute lockout)

**API Security**:
- HTTPS only (TLS 1.2+)
- CORS policy enforcement
- Rate limiting (100 requests/minute per IP)
- Request validation and sanitization

---

## 7. Data Management

### 7.1 Database-per-Service Pattern

Each microservice owns its database exclusively:

| Service | Database | Purpose |
|---------|----------|---------|
| Identity | `HRMS_IdentityDb` | Users, roles, tokens |
| Employee | `HRMS_EmployeeDb` | Employee master data |
| Workforce | `HRMS_WorkforceDb` | Leave, attendance |
| Payroll | `HRMS_PayrollDb` | Salary, payroll runs |
| Talent | `HRMS_TalentDb` | Jobs, candidates |

**Benefits**:
- Service autonomy and independence
- Technology diversity (can use different DB types)
- Fault isolation
- Independent scaling

**Challenges**:
- No cross-database joins
- Eventual consistency
- Data duplication (managed via events)

---

### 7.2 Data Consistency Strategy

**Eventual Consistency**:
- Services maintain their own data
- Updates propagated via events
- Compensating transactions for failures

**Saga Pattern** (Payroll Processing):
- Orchestrated saga using MassTransit state machine
- Multi-step workflow with compensation
- State persistence for recovery

**Soft Delete**:
- All entities use `IsDeleted` flag
- Preserves audit trail
- Maintains referential integrity

---

## 8. Deployment Architecture

### 8.1 Local Development

```mermaid
flowchart TB
    subgraph Dev["Developer Machine"]
        Frontend[Angular Dev Server<br/>Port: 4200]
        
        subgraph Services["Backend Services"]
            Identity[Identity:5001]
            Employee[Employee:5100]
            Workforce[Workforce:5003]
            Payroll[Payroll:5088]
            Talent[Talent:5112]
            Gateway[Gateway:5053]
        end
        
        subgraph Infra["Infrastructure"]
            SQL[SQL Server<br/>LocalDB/Express]
            RMQ[RabbitMQ<br/>Docker Container]
        end
    end
    
    Frontend --> Gateway
    Gateway --> Services
    Services --> SQL
    Services --> RMQ
```

**Start Command**: `.\Start-HRMS.ps1`

---

### 8.2 Docker Deployment

```mermaid
flowchart TB
    subgraph Docker["Docker Compose"]
        Frontend[Angular Container<br/>nginx:alpine]
        Gateway[Gateway Container]
        
        subgraph Services["Service Containers"]
            Identity[Identity Service]
            Employee[Employee Service]
            Workforce[Workforce Service]
            Payroll[Payroll Service]
            Talent[Talent Service]
        end
        
        SQL[SQL Server Container<br/>mcr.microsoft.com/mssql]
        RMQ[RabbitMQ Container<br/>rabbitmq:management]
        
    end
    
    Frontend --> Gateway
    Gateway --> Services
    Services --> SQL
    Services --> RMQ
    Services --> Redis
```

**Start Command**: `docker-compose up --build`

---

### 8.3 Scalability Considerations

**Horizontal Scaling**:
- Stateless services (can run multiple instances)
- Load balancer in front of API Gateway
- Database connection pooling

**Vertical Scaling**:
- Increase CPU/Memory for compute-intensive services (Payroll)
- Database optimization (indexes, query tuning)

**Caching Strategy**:
- In-memory caching for reference data
- Cache invalidation via events

---

## 9. Monitoring & Observability

### 9.1 Logging
- **Framework**: Serilog
- **Levels**: Debug, Information, Warning, Error, Fatal
- **Structured Logging**: JSON format
- **Correlation IDs**: Track requests across services

### 9.2 Health Checks
- `/health` endpoint on each service
- Database connectivity check
- RabbitMQ connectivity check
- Dependency health aggregation

### 9.3 Metrics
- Request count and latency
- Error rates
- Database query performance
- Message queue depth

---

## 10. Design Principles

1. **Single Responsibility**: Each service has one clear purpose
2. **Loose Coupling**: Services communicate via well-defined contracts
3. **High Cohesion**: Related functionality grouped together
4. **Fault Isolation**: Service failures don't cascade
5. **Independent Deployment**: Services can be deployed separately
6. **Data Ownership**: Each service owns its data exclusively
7. **API-First**: Well-documented REST APIs
8. **Event-Driven**: Asynchronous communication for cross-service workflows

---

## 11. Future Enhancements

- **Performance Module**: Appraisals, goals, KPIs
- **Learning Management**: Training, certifications
- **Expense Management**: Reimbursements, approvals
- **Asset Management**: Laptop, phone tracking
- **Notification Service**: Email, SMS, push notifications
- **Reporting Service**: Analytics, dashboards
- **Mobile App**: iOS and Android applications