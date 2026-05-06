import { Component, OnDestroy, OnInit, computed, signal } from '@angular/core';
import { MatSnackBar } from '@angular/material/snack-bar';
import { AttendanceRecord, AttendanceService } from '../../services/attendance.service';
import { TokenService } from '../../../core/services/token.service';

@Component({
  selector: 'app-clock-in-out',
  standalone: false,
  templateUrl: './clock-in-out.component.html',
  styleUrls: ['./clock-in-out.component.css']
})
export class ClockInOutComponent implements OnInit, OnDestroy {
  currentTime = signal(new Date());
  loading = signal(false);
  records = signal<AttendanceRecord[]>([]);

  private timer: ReturnType<typeof setInterval> | null = null;
  private readonly istTimeZone = 'Asia/Kolkata';
  private readonly dateKeyFormatter = new Intl.DateTimeFormat('en-CA', {
    timeZone: this.istTimeZone,
    year: 'numeric',
    month: '2-digit',
    day: '2-digit'
  });
  private readonly clockFormatter = new Intl.DateTimeFormat('en-IN', {
    timeZone: this.istTimeZone,
    hour: '2-digit',
    minute: '2-digit',
    second: '2-digit',
    hour12: false
  });
  private readonly dayFormatter = new Intl.DateTimeFormat('en-IN', {
    timeZone: this.istTimeZone,
    weekday: 'long',
    day: '2-digit',
    month: 'short',
    year: 'numeric'
  });
  private readonly shortDateFormatter = new Intl.DateTimeFormat('en-IN', {
    timeZone: this.istTimeZone,
    day: '2-digit',
    month: 'short'
  });
  private readonly dateTimeFormatter = new Intl.DateTimeFormat('en-IN', {
    timeZone: this.istTimeZone,
    day: '2-digit',
    month: 'short',
    year: 'numeric',
    hour: '2-digit',
    minute: '2-digit',
    hour12: false
  });
  private readonly timeFormatter = new Intl.DateTimeFormat('en-IN', {
    timeZone: this.istTimeZone,
    hour: '2-digit',
    minute: '2-digit',
    hour12: false
  });

  readonly clockLabel = computed(() => this.clockFormatter.format(this.currentTime()));
  readonly dateLabel = computed(() => this.dayFormatter.format(this.currentTime()));

  readonly todayRecord = computed<AttendanceRecord | null>(() => {
    const today = this.toIstDateKey(this.currentTime());
    return this.records().find(r => this.toIstDateKey(r.date) === today) ?? null;
  });

  readonly hasPunchedIn = computed(() => !!this.todayRecord()?.punchInTime);
  readonly hasPunchedOut = computed(() => !!this.todayRecord()?.punchOutTime);

  readonly lastPunchIn = computed(() => {
    const all = this.records().filter(r => this.parseIstDate(r.punchInTime));
    if (!all.length) return null;
    return all.reduce((a, b) =>
      this.parseIstDate(a.punchInTime)!.getTime() > this.parseIstDate(b.punchInTime)!.getTime() ? a : b
    ).punchInTime;
  });

  readonly lastPunchOut = computed(() => {
    const all = this.records().filter(r => this.parseIstDate(r.punchOutTime));
    if (!all.length) return null;
    return all.reduce((a, b) =>
      this.parseIstDate(a.punchOutTime)!.getTime() > this.parseIstDate(b.punchOutTime)!.getTime() ? a : b
    ).punchOutTime;
  });

  readonly todayStatus = computed(() => this.recordStatus(this.todayRecord()));

  readonly elapsedToday = computed(() => {
    const rec = this.todayRecord();
    const punchIn = this.parseIstDate(rec?.punchInTime);
    if (!punchIn) return null;

    const end = this.parseIstDate(rec?.punchOutTime) ?? this.currentTime();
    const ms = end.getTime() - punchIn.getTime();
    if (ms < 0) return null;

    const h = Math.floor(ms / 3600000);
    const m = Math.floor((ms % 3600000) / 60000);
    const s = Math.floor((ms % 60000) / 1000);
    return `${h}h ${m.toString().padStart(2, '0')}m ${s.toString().padStart(2, '0')}s`;
  });

  readonly monthHours = computed(() =>
    this.records().reduce((total, r) => total + (r.totalHoursWorked ?? 0), 0)
  );

  readonly completedDays = computed(() =>
    this.records().filter(r => ['present', 'late', 'half-day'].includes(this.statusKey(this.recordStatus(r)))).length
  );

  readonly attentionDays = computed(() =>
    this.records().filter(r => ['incomplete', 'absent'].includes(this.statusKey(this.recordStatus(r)))).length
  );

  constructor(
    private attendanceService: AttendanceService,
    private tokenService: TokenService,
    private snackBar: MatSnackBar
  ) {}

  // Only Employee role can punch in/out
  readonly isEmployee = computed(() => this.tokenService.getRoles().includes('Employee'));
  // Manager and SystemAdmin can view attendance records (read-only)
  readonly canViewAttendance = computed(() =>
    this.tokenService.getRoles().some(r => ['Employee', 'Manager', 'SystemAdmin'].includes(r))
  );

  ngOnInit(): void {
    this.timer = setInterval(() => this.currentTime.set(new Date()), 1000);
    this.loadAttendance();
  }

  ngOnDestroy(): void {
    if (this.timer) clearInterval(this.timer);
  }

  loadAttendance(): void {
    this.loading.set(true);
    const nowParts = this.istParts(this.currentTime());
    const month = Number(nowParts.month);
    const year = Number(nowParts.year);

    this.attendanceService.getMyAttendance(month, year).subscribe({
      next: r => {
        const data = (r as any)?.data ?? (r as any)?.value ?? r;
        this.records.set(Array.isArray(data) ? data : []);
        this.loading.set(false);
      },
      error: err => {
        const msg = err?.error?.message ?? err?.message ?? 'Failed to load attendance';
        this.snackBar.open(msg, 'Close', { duration: 4000 });
        this.loading.set(false);
      }
    });
  }

  punchIn(): void {
    if (this.hasPunchedIn()) return;
    this.loading.set(true);
    this.attendanceService.punchIn().subscribe({
      next: (r: any) => {
        const msg = r?.message ?? r?.data ?? 'Punched in successfully';
        this.snackBar.open(msg, 'Close', { duration: 3000 });
        this.loadAttendance();
      },
      error: err => {
        this.snackBar.open(err?.error?.message ?? 'Failed to punch in', 'Close', { duration: 3000 });
        this.loading.set(false);
      }
    });
  }

  punchOut(): void {
    if (!this.hasPunchedIn() || this.hasPunchedOut()) return;
    this.loading.set(true);
    this.attendanceService.punchOut().subscribe({
      next: (r: any) => {
        const msg = r?.message ?? r?.data ?? 'Punched out successfully';
        this.snackBar.open(msg, 'Close', { duration: 3000 });
        this.loadAttendance();
      },
      error: err => {
        this.snackBar.open(err?.error?.message ?? 'Failed to punch out', 'Close', { duration: 3000 });
        this.loading.set(false);
      }
    });
  }

  recordStatus(rec: AttendanceRecord | null | undefined): string {
    if (!rec || !rec.punchInTime) return 'Absent';

    if (rec.punchInTime && !rec.punchOutTime) {
      return this.toIstDateKey(rec.date) === this.toIstDateKey(this.currentTime()) ? 'Clocked In' : 'Incomplete';
    }

    const status = (rec.status || 'Present').trim();
    if (status.toLowerCase() === 'inprogress') return 'Clocked In';
    if (status.toLowerCase() === 'halfday') return 'Half Day';
    return status || 'Present';
  }

  statusKey(status: string): string {
    return status.toLowerCase().replace(/\s+/g, '-');
  }

  formatDate(value: string | null | undefined): string {
    const date = this.parseIstDate(value);
    return date ? this.shortDateFormatter.format(date) : '-';
  }

  formatTime(value: string | null | undefined): string {
    const date = this.parseIstDate(value);
    return date ? this.timeFormatter.format(date) : '-';
  }

  formatDateTime(value: string | null | undefined): string {
    const date = this.parseIstDate(value);
    return date ? this.dateTimeFormatter.format(date) : '-';
  }

  formatHours(hours: number | null | undefined): string {
    if (!hours || hours <= 0) return '-';
    const h = Math.floor(hours);
    const m = Math.floor((hours - h) * 60);
    const s = Math.round((hours - h - m / 60) * 3600);
    return `${h}h ${m.toString().padStart(2, '0')}m ${s.toString().padStart(2, '0')}s`;
  }

  private parseIstDate(value: string | null | undefined): Date | null {
    if (!value) return null;
    const trimmed = value.trim();
    if (!trimmed) return null;

    const hasZone = /(?:z|[+-]\d{2}:?\d{2})$/i.test(trimmed);
    const normalized = hasZone
      ? trimmed
      : /^\d{4}-\d{2}-\d{2}$/.test(trimmed)
        ? `${trimmed}T00:00:00+05:30`
        : `${trimmed}+05:30`;

    const date = new Date(normalized);
    return Number.isNaN(date.getTime()) ? null : date;
  }

  private toIstDateKey(value: Date | string | null | undefined): string {
    const date = value instanceof Date ? value : this.parseIstDate(value);
    if (!date) return '';

    const parts = this.istParts(date);
    return `${parts.year}-${parts.month}-${parts.day}`;
  }

  private istParts(date: Date): { year: string; month: string; day: string } {
    const parts = this.dateKeyFormatter.formatToParts(date);
    const get = (type: string) => parts.find(part => part.type === type)?.value ?? '';
    return { year: get('year'), month: get('month'), day: get('day') };
  }
}
