import { Component, OnInit, OnDestroy, signal, computed, inject, NgZone } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { MatSnackBar } from '@angular/material/snack-bar';
import { of, finalize } from 'rxjs';
import { catchError } from 'rxjs/operators';
import { TokenService } from '../../../core/services/token.service';
import { CurrentEmployeeService } from '../../../core/services/current-employee.service';
import { environment } from '../../../../environments/environment';
import { AttendanceRecord, AttendanceService } from '../../../attendance/services/attendance.service';
import { LeaveService, LeaveRequest } from '../../../leave/services/leave.service';
import { Employee } from '../../../employee/models/employee.model';

export interface LeaveBalance {
  leaveType: string;
  balance: number;
  used: number;
  total: number;
  color: string;
  bg: string;
  icon: string;
}

@Component({
  selector: 'app-employee-dashboard',
  standalone: false,
  templateUrl: './employee-dashboard.component.html',
  styleUrls: ['./employee-dashboard.component.css']
})
export class EmployeeDashboardComponent implements OnInit, OnDestroy {
  private readonly zone = inject(NgZone);
  userName = '';
  currentTime = signal('');

  // Signals for reactive state
  clockedIn       = signal(false);
  clockedInSince  = signal('');
  employeeProfile = signal<Employee | null>(null);
  leaveBalances   = signal<LeaveBalance[]>([]);
  leaveLoading    = signal(true);
  leaveError      = signal('');
  profileLoading  = signal(true);
  recentLeaves    = signal<LeaveRequest[]>([]);
  recentLeavesLoading = signal(false);

  /** Excludes Unpaid/LOP — these are payroll deductions, not plannable leave */
  private readonly LOP_TYPES = ['unpaid', 'lop', 'loss of pay', 'unpaid leave'];
  readonly displayLeaveBalances = computed(() =>
    this.leaveBalances().filter(b =>
      !this.LOP_TYPES.includes((b.leaveType ?? '').toLowerCase())
    )
  );

  private clockTimerId?: ReturnType<typeof setInterval>;
  private attendanceRecords: AttendanceRecord[] = [];

  private readonly istTimeZone = 'Asia/Kolkata';
  private readonly istDateFormatter = new Intl.DateTimeFormat('en-CA', {
    timeZone: this.istTimeZone, year: 'numeric', month: '2-digit', day: '2-digit'
  });
  private readonly istTimeFormatter = new Intl.DateTimeFormat('en-IN', {
    timeZone: this.istTimeZone, hour: '2-digit', minute: '2-digit', second: '2-digit', hour12: true
  });

  constructor(
    private tokenService: TokenService,
    private http: HttpClient,
    private attendanceService: AttendanceService,
    private leaveService: LeaveService,
    private currentEmployeeService: CurrentEmployeeService,
    private snackBar: MatSnackBar
  ) {}

  ngOnInit(): void {
    const d = this.tokenService.getDecodedToken();
    this.userName = d ? `${d.firstName} ${d.lastName}`.trim() : 'User';
    this.updateClock();
    this.zone.runOutsideAngular(() => {
      this.clockTimerId = setInterval(() => {
        this.zone.run(() => this.updateClock());
      }, 1000);
    });
    this.loadEmployeeProfile();
    this.loadAttendance();
  }

  ngOnDestroy(): void {
    if (this.clockTimerId) clearInterval(this.clockTimerId);
  }

  private updateClock(): void {
    this.currentTime.set(this.istTimeFormatter.format(new Date()));
  }

  private loadEmployeeProfile(): void {
    this.profileLoading.set(true);
    this.currentEmployeeService.load();

    const wait = () => {
      if (!this.currentEmployeeService.resolved()) { setTimeout(wait, 50); return; }
      const p = this.currentEmployeeService.profile();
      if (p && p !== 'loading') {
        this.employeeProfile.set(p as Employee);
        this.profileLoading.set(false);
        this.loadLeaveBalanceForProfile(p as Employee);
      } else {
        this.employeeProfile.set(null);
        this.profileLoading.set(false);
        this.loadLeaveBalance(null);
      }
    };
    wait();
  }

  private loadLeaveBalanceForProfile(profile: Employee): void {
    const roles = this.tokenService.getRoles();
    const adminOnly = roles.some(r => ['SystemAdmin'].includes(r)) && !roles.includes('Employee');
    if (adminOnly && !profile.employeeCode) {
      this.leaveError.set('Leave balances are available for employee profiles only.');
      this.leaveBalances.set([]);
      this.leaveLoading.set(false);
      return;
    }

    this.loadLeaveBalance(profile.id);
    this.loadRecentLeaves(profile.id);
  }

  private loadAttendance(): void {
    const parts = this.istParts(new Date());
    this.attendanceService.getMyAttendance(Number(parts.month), Number(parts.year))
      .pipe(catchError(() => of(null)))
      .subscribe(r => {
        const data = (r as any)?.data ?? (r as any)?.value ?? r;
        this.attendanceRecords = Array.isArray(data) ? data : [];
        this.syncTodayAttendance();
      });
  }

  private syncTodayAttendance(): void {
    const today = this.toIstDateKey(new Date());
    const record = this.attendanceRecords.find(r => this.toIstDateKey(r.date) === today);
    this.clockedIn.set(!!record?.punchInTime && !record?.punchOutTime);
    this.clockedInSince.set(this.clockedIn() ? this.formatPunchTime(record?.punchInTime) : '');
  }

  private loadLeaveBalance(empId: string | null): void {
    // Use employee profile ID; fall back to JWT sub
    const id = empId || this.tokenService.getUserId();
    if (!id) {
      this.leaveError.set('Contact HR to assign your leave balances.');
      this.leaveLoading.set(false);
      return;
    }

    this.leaveLoading.set(true);
    this.leaveError.set('');

    this.http.get<any>(`${environment.apiUrl}/api/v1/LeaveBalance/${id}`)
      .pipe(
        catchError(() => of(null)),
        finalize(() => this.leaveLoading.set(false))
      )
      .subscribe(data => {
        const raw: any[] = Array.isArray(data) ? data : (data?.data ?? data?.value ?? []);
        const mapped = raw.map((b: any) => ({
          leaveType: b.leaveType ?? b.type ?? 'Leave',
          balance:   b.remainingDays ?? b.remaining ?? b.balance ?? 0,
          used:      b.usedDays ?? b.used ?? 0,
          total:     b.totalDays ?? b.total ?? b.entitlement ?? 0,
          color:     this.leaveColor(b.leaveType ?? b.type),
          bg:        this.leaveBg(b.leaveType ?? b.type),
          icon:      this.leaveIcon(b.leaveType ?? b.type)
        }));

        // Filter out entries where all values are 0 (uninitialized)
        const valid = mapped.filter(b => b.total > 0);

        if (valid.length > 0) {
          this.leaveBalances.set(valid);
        } else {
          // No real balances — show HR contact message
          this.leaveError.set('Leave balances not yet assigned. Please contact HR.');
          this.leaveBalances.set([]);
        }
      });
  }

  private loadRecentLeaves(empId: string): void {
    this.recentLeavesLoading.set(true);
    this.leaveService.getAll(empId).pipe(
      catchError(() => of({ data: [] })),
      finalize(() => this.recentLeavesLoading.set(false))
    ).subscribe(res => {
      const allLeaves = res?.data || [];
      // Show up to 3 most recent
      this.recentLeaves.set(allLeaves.slice(0, 3));
    });
  }

  punchIn(): void {
    if (this.clockedIn()) return;
    this.attendanceService.punchIn().subscribe({
      next: () => this.loadAttendance(),
      error: err => this.snackBar.open(err?.error?.message ?? 'Failed to punch in', 'Close', { duration: 3000 })
    });
  }

  punchOut(): void {
    if (!this.clockedIn()) return;
    this.attendanceService.punchOut().subscribe({
      next: () => this.loadAttendance(),
      error: err => this.snackBar.open(err?.error?.message ?? 'Failed to punch out', 'Close', { duration: 3000 })
    });
  }

  get greeting(): string {
    const h = new Date().getHours();
    if (h < 12) return 'Good morning';
    if (h < 17) return 'Good afternoon';
    return 'Good evening';
  }

  get profileName(): string {
    const p = this.employeeProfile();
    return p?.fullName ?? [p?.firstName, p?.lastName].filter(Boolean).join(' ') ?? this.userName;
  }

  get profileRole(): string { return this.employeeProfile()?.designation ?? 'Employee'; }

  get profileInitials(): string {
    return (this.profileName || this.userName || 'E')
      .split(' ').filter(Boolean).map((n: string) => n[0]).slice(0, 2).join('').toUpperCase();
  }

  /** Profile completion % based on the 4 editable field groups (25% each) */
  get profileCompletion(): number {
    const p = this.employeeProfile();
    if (!p) return 0;
    const groups = [
      p.personalEmail,                          // Personal email
      p.phone,                                  // Phone
      p.address,                                // Address
      (p as any).emergencyContactName           // Emergency contact
    ];
    const filled = groups.filter(f => f && String(f).trim()).length;
    return Math.round((filled / groups.length) * 100);
  }

  get profileCompletionLabel(): string {
    const pct = this.profileCompletion;
    if (pct >= 100) return 'Profile complete!';
    const p = this.employeeProfile();
    const missing: string[] = [];
    if (!p?.personalEmail)                  missing.push('personal email');
    if (!p?.phone)                          missing.push('phone number');
    if (!p?.address)                        missing.push('address');
    if (!(p as any)?.emergencyContactName)  missing.push('emergency contact');
    return `Profile ${pct}% complete — add your ${missing[0] ?? 'details'} to complete setup.`;
  }

  v(value: string | null | undefined): string {
    return value && String(value).trim() ? String(value) : '—';
  }

  private leaveColor(type: string): string {
    const t = (type ?? '').toLowerCase();
    if (t.includes('sick'))                    return '#b71c1c';
    if (t.includes('casual'))                  return '#1565c0';
    if (t.includes('earned') || t.includes('annual')) return '#2e7d32';
    return '#475569';
  }

  private leaveBg(type: string): string {
    const t = (type ?? '').toLowerCase();
    if (t.includes('sick'))                    return '#ffebee';
    if (t.includes('casual'))                  return '#e3f2fd';
    if (t.includes('earned') || t.includes('annual')) return '#e8f5e9';
    return '#f1f5f9';
  }

  private leaveIcon(type: string): string {
    const t = (type ?? '').toLowerCase();
    if (t.includes('sick'))                    return 'local_hospital';
    if (t.includes('casual'))                  return 'beach_access';
    if (t.includes('earned') || t.includes('annual')) return 'star';
    return 'money_off';
  }

  private parseIstDate(value: string | null | undefined): Date | null {
    if (!value) return null;
    const trimmed = value.trim();
    const hasZone = /(?:z|[+-]\d{2}:?\d{2})$/i.test(trimmed);
    const normalized = hasZone ? trimmed
      : /^\d{4}-\d{2}-\d{2}$/.test(trimmed) ? `${trimmed}T00:00:00+05:30`
      : `${trimmed}+05:30`;
    const d = new Date(normalized);
    return isNaN(d.getTime()) ? null : d;
  }

  private formatPunchTime(value: string | null | undefined): string {
    const d = this.parseIstDate(value);
    return d ? this.istTimeFormatter.format(d) : '';
  }

  private toIstDateKey(value: Date | string | null | undefined): string {
    const d = value instanceof Date ? value : this.parseIstDate(value);
    if (!d) return '';
    const p = this.istParts(d);
    return `${p.year}-${p.month}-${p.day}`;
  }

  private istParts(date: Date): { year: string; month: string; day: string } {
    const parts = this.istDateFormatter.formatToParts(date);
    const get = (t: string) => parts.find(p => p.type === t)?.value ?? '';
    return { year: get('year'), month: get('month'), day: get('day') };
  }
}
