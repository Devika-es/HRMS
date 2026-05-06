# PeopleCore HRMS — Angular 21 Frontend

## Project Status: ✅ Core Complete, 🎨 Visual Polish In Progress

### What's Built & Working

**✅ Authentication**
- Login page (purple gradient theme, animated orbs, company branding)
- Register page (3-step process, password strength indicator)
- JWT token management with auto-refresh
- Role-based routing and guards

**✅ Dashboards (5 role-based views)**
- Admin: KPI cards, Quick Actions list, System Overview with live data
- Payroll: Stat cards, Payroll/Salary modules
- Recruiter: Job stats, Pipeline access
- Employee: Leave/Attendance/Appraisal shortcuts
- Candidate: Job search hero, Selection journey pipeline

**✅ Employee Module**
- List with search/filter/pagination
- Detail view with tabs (Personal, Employment)
- Create form with validation
- Status management

**✅ Leave Module**
- Apply leave with balance cards
- Leave history (My Requests tab)
- Manager approvals (Pending Approvals tab)
- Real-time balance display

**✅ Attendance Module**
- Clock In/Out with live time display
- Punch status tracking

**✅ Payroll Module**
- Payroll run initiation
- HR/Finance approval workflow
- Payroll details table with LOP deduction
- Salary structure creation
- Salary assignment to employees

**✅ Recruitment Module**
- Job requisitions (create, list, status)
- Job postings (list with applicant count)
- Candidate pipeline (Kanban board with stage transitions)
- Add candidate form

**✅ Performance Module**
- Performance cycles (create, list)
- Goal setting
- Self appraisal
- Manager review
- Appraisal creation (HR)

**✅ Offboarding Module**
- Resignation submission
- Resignation list with FnF status
- Exit interview form
- FnF settlement processing
- Letter generation (Experience, Relieving)

---

### Design System

**Color Palette (Monochromatic Blue)**
- Primary: `#1e40af` → `#3b82f6` (Deep to Bright Blue)
- Dark: `#0f172a` → `#1e3a5f` (Navy to Midnight)
- Accent: `#e040fb` → `#7c4dff` (Purple gradient for highlights)
- Success: `#16a34a`, Warning: `#f59e0b`, Error: `#ef4444`
- Neutrals: `#f8fafc` (bg), `#e2e8f0` (border), `#94a3b8` (muted text)

**Typography**
- Font: Plus Jakarta Sans (primary), Inter (fallback)
- Base: 15px body, 24px h1, 20px h2, 17px h3
- Weights: 800 (headings), 700 (labels), 600 (nav), 500 (body)

**Components**
- Cards: 14px border-radius, subtle shadow, 1px border
- Buttons: 12px border-radius, 52px height, gradient backgrounds
- Inputs: 12px border-radius, 50-52px height, focus rings
- Tables: uppercase headers, hover states, status badges

---

### API Integration

**Gateway:** `http://localhost:5053`

**Endpoints Wired:**
- `/api/v1/Auth/*` — Login, Register, Logout
- `/api/Employees` — CRUD operations
- `/api/v1/Leave/*` — Apply, Approve, Reject, Balance
- `/api/v1/Attendance/*` — Punch In/Out
- `/api/v1/payroll/*` — Runs, Structures, Assignments
- `/api/v1/recruitment/*` — Requisitions, Jobs, Candidates, Pipeline
- `/api/v1/performance/*` — Cycles, Goals, Appraisals
- `/api/v1/offboarding/*` — Resignations, Exit, FnF

---

### Running the Application

**Backend:**
```powershell
cd C:\HRMS_SPRINT\HRMS\backend
dotnet run --project src/Gateway/HRMS.Gateway/HRMS.Gateway.csproj
```

**Frontend:**
```powershell
cd C:\HRMS_SPRINT\HRMS\frontend
ng serve
```

Open **http://localhost:4200**

---

### Test Credentials

| Role | Email | Password |
|---|---|---|
| SuperAdmin | `arjun.krishnamurthy@peoplecore.in` | `Arjun@Kr1shna#2024` |
| HR Manager | `priya.mehta@peoplecore.in` | `Priya@M3hta#2024` |
| Payroll Admin | `vikram.nair@peoplecore.in` | `V1kram@Na1r#2024` |
| HR Executive | `deepa.iyer@peoplecore.in` | `D33pa@Iy3r#2024` |
| Employee | `rahul.sharma@peoplecore.in` | `R@hul$Sh@rma#2024` |
| System Admin | `admin@peoplecore.in` | `Admin@PeopleCore#2024` |

---

### Next Steps (Visual Polish)

**Priority 1 — Employee Module**
- [ ] Add avatar column to employee list
- [ ] Redesign employee detail with more tabs
- [ ] Multi-step wizard for employee creation
- [ ] Add org chart visualization

**Priority 2 — Leave Module**
- [ ] Calendar view for leave requests
- [ ] Leave balance dashboard with charts
- [ ] Approval timeline visualization

**Priority 3 — Attendance**
- [ ] Attendance calendar view
- [ ] Weekly/monthly summary cards
- [ ] Geolocation display

**Priority 4 — Payroll**
- [ ] Payroll status timeline
- [ ] Salary breakdown charts
- [ ] Payslip preview/download

**Priority 5 — Recruitment**
- [ ] Drag-and-drop Kanban
- [ ] Candidate profile cards
- [ ] Interview scheduling calendar

**Priority 6 — Performance**
- [ ] Goal progress tracking
- [ ] Rating distribution charts
- [ ] Appraisal timeline

---

### Architecture

```
frontend/src/app/
├── core/                    # Singletons
│   ├── guards/              # Auth, Role guards
│   ├── interceptors/        # Auth, Error interceptors
│   ├── services/            # Token service
│   └── models/              # ApiResponse model
├── shared/                  # Reusable
│   ├── components/          # Navbar, Sidebar, Spinner, Dialog
│   ├── models/              # All TypeScript interfaces
│   └── pipes/               # Date, Currency pipes
├── auth/                    # Login, Register
├── dashboard/               # Role-based dashboards
├── employee/                # Employee CRUD
├── leave/                   # Leave management
├── attendance/              # Clock In/Out
├── payroll/                 # Payroll runs, Salary
├── recruitment/             # Jobs, Pipeline, Requisitions
├── performance/             # Cycles, Appraisals, Goals
└── offboarding/             # Resignations, FnF, Exit
```

**State Management:** NgRx for auth state only (login/logout)
**Routing:** Lazy-loaded feature modules with AuthGuard + RoleGuard
**HTTP:** Functional interceptors for token injection and error handling

---

### Known Issues

1. Some backend endpoints return arrays directly, others wrap in `ApiResult<T>` — handled with fallback logic
2. Job API returns `jobId` field, model expects `id` — both supported
3. Material Icons require Google Fonts CDN — added to `index.html`
4. Browser caching — use Ctrl+Shift+R for hard refresh after updates

---

### Build & Deploy

**Development Build:**
```powershell
ng build --configuration=development
```

**Production Build:**
```powershell
ng build --configuration=production
```

Output: `dist/frontend/`

**Serve Locally:**
```powershell
ng serve --open
```

---

Built with Angular 21, Material Design, NgRx, and TypeScript.
