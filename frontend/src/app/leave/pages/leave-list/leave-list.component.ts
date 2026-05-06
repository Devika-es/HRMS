import { Component, OnInit, signal, computed } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { MatSnackBar } from '@angular/material/snack-bar';
import { LeaveService, LeaveBalance, LeaveRequest } from '../../services/leave.service';
import { TokenService } from '../../../core/services/token.service';
import { environment } from '../../../../environments/environment';

export interface EmployeeInfo {
  fullName: string;
  employeeCode: string;
  department: string;
  email: string;
  employeeId: string;
}

@Component({
  selector: 'app-leave-list',
  standalone: false,
  templateUrl: './leave-list.component.html',
  styleUrls: ['./leave-list.component.css']
})
export class LeaveListComponent implements OnInit {
  requests      = signal<LeaveRequest[]>([]);
  loading       = signal(false);
  canApproveLeaves = false;
  activeTab     = 0;
  private myEmployeeId = '';
  private currentEmail = '';

  // employeeId → EmployeeInfo (from Employee API)
  private empById    = signal<Record<string, EmployeeInfo>>({});
  // email (lowercase) → EmployeeInfo
  private empByEmail = signal<Record<string, EmployeeInfo>>({});
  // leaveRequestId → EmployeeInfo (resolved via email search for unmatched requests)
  private resolvedByReqId = signal<Record<string, EmployeeInfo>>({});

  // employeeId → LeaveBalance[]
  balancesByEmployee = signal<Record<string, LeaveBalance[]>>({});

  rejecting         = signal<Record<string, boolean>>({});
  rejectionReasons  = signal<Record<string, string>>({});
  removing          = signal<Record<string, boolean>>({});

  readonly pendingRequests = computed(() =>
    this.requests().filter(r => r.status?.toLowerCase() === 'pending')
  );
  // For managers: show ALL requests in "My Requests" tab (full history view)
  // For employees: show only their own requests (already filtered by backend)
  readonly myRequests = computed(() => this.requests());

  constructor(
    private leaveService: LeaveService,
    private tokenService: TokenService,
    private http: HttpClient,
    private snackBar: MatSnackBar
  ) {}

  ngOnInit(): void {
    const roles = this.tokenService.getRoles();
    this.currentEmail = this.tokenService.getEmail().toLowerCase();
    // Manager and SystemAdmin can see the approval queue
    this.canApproveLeaves = roles.some(r => ['Manager', 'SystemAdmin'].includes(r));

    this.loadCurrentEmployee(() => {
      if (this.canApproveLeaves) {
        this.loadAllEmployees(() => this.load());
      } else {
        this.load();
      }
    });
  }

  private loadCurrentEmployee(done: () => void): void {
    // Managers/approvers: skip employee profile lookup — call done() immediately
    // They see all requests regardless of whether they have an employee profile
    if (this.canApproveLeaves) {
      done();
      return;
    }

    // For regular employees, find their profile to filter their own requests
    const email = this.currentEmail;
    this.http.get<any>(`${environment.apiUrl}/api/v1/employees?search=${encodeURIComponent(email)}&pageSize=5`)
      .subscribe({
        next: (r: any) => {
          const items: any[] = r?.data?.items ?? r?.data ?? (Array.isArray(r) ? r : []);
          const emp = items.find((e: any) => e.email?.toLowerCase() === email);
          if (emp) {
            this.myEmployeeId = emp.id;
            done();
          } else {
            // No employee profile — show empty state gracefully
            this.requests.set([]);
            this.loading.set(false);
            this.leaveService.pendingCount.set(0);
          }
        },
        error: () => {
          this.requests.set([]);
          this.loading.set(false);
        }
      });
  }

  /** Fetch all employees and build ID + email lookup maps */
  private loadAllEmployees(callback: () => void): void {
    this.http.get<any>(`${environment.apiUrl}/api/v1/employees?pageSize=500`).subscribe({
      next: (res: any) => {
        const items: any[] = res?.data?.items ?? res?.data ?? (Array.isArray(res) ? res : []);
        const byId:    Record<string, EmployeeInfo> = {};
        const byEmail: Record<string, EmployeeInfo> = {};

        for (const emp of items) {
          const info: EmployeeInfo = {
            fullName:     (emp.fullName ?? `${emp.firstName ?? ''} ${emp.lastName ?? ''}`).trim(),
            employeeCode: emp.employeeCode ?? '',
            department:   emp.department ?? '',
            email:        (emp.email ?? '').toLowerCase(),
            employeeId:   emp.id ?? ''
          };
          if (emp.id)    byId[emp.id]                    = info;
          if (emp.email) byEmail[emp.email.toLowerCase()] = info;
        }

        this.empById.set(byId);
        this.empByEmail.set(byEmail);
        callback();
      },
      error: () => callback()
    });
  }

  load(): void {
    this.loading.set(true);
    const idParam = this.canApproveLeaves ? undefined : (this.myEmployeeId || undefined);
    this.leaveService.getAll(idParam).subscribe({
      next: r => {
        const reqs = r.data ?? [];
        this.requests.set(reqs);
        this.leaveService.pendingCount.set(
          this.canApproveLeaves ? reqs.filter(x => x.status?.toLowerCase() === 'pending').length : 0
        );
        this.loading.set(false);

        if (this.canApproveLeaves) {
          this.resolveEmployeesForRequests(reqs);
          this.loadBalancesForRequests(reqs);
        }
      },
      error: err => {
        this.loading.set(false);
        this.snackBar.open(err?.error?.message ?? 'Could not load leave requests.', 'Close', { duration: 4000 });
      }
    });
  }

  /**
   * For each request where the employee profile GUID lookup fails,
   * search by the stored email to get the real employee profile name.
   */
  private resolveEmployeesForRequests(reqs: LeaveRequest[]): void {
    for (const req of reqs) {
      // Already resolved by ID map — nothing to do
      if (this.empById()[req.employeeId]) continue;

      // Try email map first (fast, no HTTP)
      const email = (req.employeeEmail ?? req.createdBy ?? '').toLowerCase();
      if (email && this.empByEmail()[email]) continue;

      // Fall back: search Employee API by email to get the real profile
      if (!email) continue;

      this.http.get<any>(`${environment.apiUrl}/api/v1/employees?search=${encodeURIComponent(email)}&pageSize=10`)
        .subscribe({
          next: (res: any) => {
            const items: any[] = res?.data?.items ?? res?.data ?? (Array.isArray(res) ? res : []);
            // Find exact email match — never use partial/fuzzy match to avoid wrong names
            const match = items.find((e: any) => e.email?.toLowerCase() === email);
            if (!match) return;

            const info: EmployeeInfo = {
              fullName:     (match.fullName ?? `${match.firstName ?? ''} ${match.lastName ?? ''}`).trim(),
              employeeCode: match.employeeCode ?? '',
              department:   match.department ?? '',
              email:        email,
              employeeId:   match.id ?? req.employeeId
            };

            this.resolvedByReqId.update(m => ({ ...m, [req.id]: info }));

            // Also load balance for the resolved employee ID
            const empId = match.id ?? req.employeeId;
            if (empId && !this.balancesByEmployee()[empId]) {
              this.fetchBalance(empId);
            }
          },
          error: () => {} // non-fatal
        });
    }
  }

  private loadBalancesForRequests(reqs: LeaveRequest[]): void {
    const ids = Array.from(new Set(reqs.map(r => r.employeeId).filter(Boolean)));
    for (const id of ids) {
      if (!this.balancesByEmployee()[id]) this.fetchBalance(id);
    }
  }

  private fetchBalance(employeeId: string): void {
    this.leaveService.getBalances(employeeId).subscribe({
      next: balances => {
        this.balancesByEmployee.update(m => ({ ...m, [employeeId]: balances ?? [] }));
      },
      error: () => {
        this.balancesByEmployee.update(m => ({ ...m, [employeeId]: [] }));
      }
    });
  }

  /** Resolve employee info for a leave request — exact match only, no name guessing */
  getEmployeeInfo(req: LeaveRequest): EmployeeInfo {
    // 1. Resolved via email search (most reliable for cross-service ID mismatch)
    const resolved = this.resolvedByReqId()[req.id];
    if (resolved) return resolved;

    // 2. Direct employee profile GUID match
    const byId = this.empById()[req.employeeId];
    if (byId) return byId;

    // 3. Email match
    const email = (req.employeeEmail ?? req.createdBy ?? '').toLowerCase();
    if (email) {
      const byEmail = this.empByEmail()[email];
      if (byEmail) return byEmail;
    }

    const requestName = (req.employeeName ?? '').trim();
    if (requestName && !this.looksLikeEmail(requestName)) {
      return {
        fullName:     requestName,
        employeeCode: req.employeeCode ?? '',
        department:   req.department ?? '',
        email:        email,
        employeeId:   req.employeeId
      };
    }

    const fallbackName = this.nameFromEmail(email) ?? 'Employee profile unavailable';

    // 4. Fallback for legacy rows while the cross-service profile lookup finishes.
    return {
      fullName:     fallbackName,
      employeeCode: '',
      department:   '',
      email:        email,
      employeeId:   req.employeeId
    };
  }

  getRemainingBalance(req: LeaveRequest): string {
    const info = this.getEmployeeInfo(req);
    const empId = info.employeeId || req.employeeId;
    const balances = this.balancesByEmployee()[empId];
    if (balances === undefined) return 'loading...';
    const b = balances.find(b => b.leaveType?.toLowerCase() === req.leaveType?.toLowerCase());
    return b !== undefined ? `${b.remainingDays} days` : '0 days';
  }

  getWorkingDays(req: LeaveRequest): number {
    if (req.workingDays) return req.workingDays;
    return this.countWorkingDays(req.startDate, req.endDate);
  }

  private countWorkingDays(start: string, end: string): number {
    const s = new Date(start), e = new Date(end);
    if (isNaN(s.getTime()) || isNaN(e.getTime()) || e < s) return 0;
    let days = 0;
    const cur = new Date(s);
    while (cur <= e) {
      const d = cur.getDay();
      if (d !== 0 && d !== 6) days++;
      cur.setDate(cur.getDate() + 1);
    }
    return days;
  }

  approve(id: string): void {
    this.leaveService.approve(id).subscribe({
      next: () => this.removeAfterAction(id, 'Leave approved'),
      error: err => this.snackBar.open(err?.error?.message ?? 'Could not approve leave.', 'Close', { duration: 4000 })
    });
  }

  showReject(id: string): void {
    this.rejecting.update(m => ({ ...m, [id]: true }));
  }

  updateRejectReason(id: string, reason: string): void {
    this.rejectionReasons.update(m => ({ ...m, [id]: reason }));
  }

  reject(id: string): void {
    const reason = (this.rejectionReasons()[id] ?? '').trim();
    if (!reason) {
      this.snackBar.open('Enter a rejection reason before rejecting.', 'Close', { duration: 3000 });
      return;
    }
    this.leaveService.reject(id, reason).subscribe({
      next: () => this.removeAfterAction(id, 'Leave rejected'),
      error: err => this.snackBar.open(err?.error?.message ?? 'Could not reject leave.', 'Close', { duration: 4000 })
    });
  }

  cancel(id: string): void {
    this.leaveService.cancel(id).subscribe({
      next: () => {
        this.requests.update(items => items.map(r => r.id === id ? { ...r, status: 'Cancelled' } : r));
        this.snackBar.open('Leave cancelled', 'Close', { duration: 3000 });
      },
      error: err => this.snackBar.open(err?.error?.message ?? 'Could not cancel leave.', 'Close', { duration: 4000 })
    });
  }

  private removeAfterAction(id: string, message: string): void {
    this.removing.update(m => ({ ...m, [id]: true }));
    setTimeout(() => {
      this.requests.update(items => items.filter(r => r.id !== id));
      this.leaveService.pendingCount.update(c => Math.max(0, c - 1));
    }, 200);
    this.snackBar.open(message, 'Close', { duration: 3000 });
  }

  canCancel(req: LeaveRequest): boolean {
    return req.status?.toLowerCase() === 'pending' && this.isMyRequest(req);
  }

  /**
   * Whether the current user can approve/reject this specific request.
   * - Employee leave → Manager or SystemAdmin
   * - Manager / PayrollAdmin / RecruitmentManager leave → SystemAdmin only
   */
  canApproveRequest(req: LeaveRequest): boolean {
    if (req.status?.toLowerCase() !== 'pending') return false;
    const myRoles = this.tokenService.getRoles();
    const isSystemAdmin = myRoles.includes('SystemAdmin');
    const isManager     = myRoles.includes('Manager');
    const applicantRole = (req.applicantRole ?? 'Employee');
    const isApplicantEmployee = applicantRole === 'Employee';

    if (isApplicantEmployee) return isManager || isSystemAdmin;
    return isSystemAdmin; // Manager/PayrollAdmin/RecruitmentManager leave → SystemAdmin only
  }

  private isMyRequest(req: LeaveRequest): boolean {
    const email = (req.employeeEmail ?? req.createdBy ?? '').toLowerCase();
    return (!!this.myEmployeeId && req.employeeId === this.myEmployeeId) || (!!email && email === this.currentEmail);
  }

  getInitials(name: string): string {
    if (!name) return 'NA';
    return name.split(' ').filter(Boolean).slice(0, 2).map(p => p[0]).join('').toUpperCase();
  }

  getStatusClass(status: string): string {
    const map: Record<string, string> = {
      pending: 'status-pending', approved: 'status-approved',
      rejected: 'status-rejected', cancelled: 'status-cancelled'
    };
    return map[status?.toLowerCase()] ?? '';
  }

  getStatusLabel(status: string): string {
    return status?.toLowerCase() === 'pending' ? 'Pending Approval' : status;
  }

  displayEmployeeCode(emp: EmployeeInfo): string {
    return emp.employeeCode?.startsWith('EMP-') ? emp.employeeCode : '';
  }

  private looksLikeEmail(value: string): boolean {
    return /^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(value);
  }

  private nameFromEmail(email: string): string | null {
    if (!this.looksLikeEmail(email)) return null;
    const localPart = email.split('@')[0].replace(/[._-]+/g, ' ').trim();
    if (!localPart) return null;
    return localPart
      .split(' ')
      .filter(Boolean)
      .map(part => part.charAt(0).toUpperCase() + part.slice(1).toLowerCase())
      .join(' ');
  }
}
