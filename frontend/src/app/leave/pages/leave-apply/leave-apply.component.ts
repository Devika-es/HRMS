import { Component, OnInit, computed, signal } from '@angular/core';
import { FormBuilder, FormGroup, Validators } from '@angular/forms';
import { HttpClient } from '@angular/common/http';
import { MatSnackBar } from '@angular/material/snack-bar';
import { LeaveService, LeaveBalance } from '../../services/leave.service';
import { TokenService } from '../../../core/services/token.service';
import { environment } from '../../../../environments/environment';
import { CurrentEmployeeService } from '../../../core/services/current-employee.service';

@Component({
  selector: 'app-leave-apply',
  standalone: false,
  templateUrl: './leave-apply.component.html',
  styleUrls: ['./leave-apply.component.css']
})
export class LeaveApplyComponent implements OnInit {
  form: FormGroup;
  loading = signal(false);
  balances = signal<LeaveBalance[]>([]);
  leaveTypes = signal<string[]>(['Sick', 'Casual', 'Earned', 'Unpaid']);
  calculatedDays = signal<number | null>(null);
  private employeeId = '';
  private employeeEmail = '';

  selectedBalance = computed(() => {
    const type = this.form?.get('leaveType')?.value;
    return this.balances().find(b => b.leaveType === type)?.remainingDays ?? 0;
  });

  exceedsBalance = computed(() => {
    const type = this.form?.get('leaveType')?.value;
    const days = this.calculatedDays() ?? 0;
    return type !== 'Unpaid' && days > this.selectedBalance();
  });

  constructor(
    private fb: FormBuilder,
    private leaveService: LeaveService,
    private tokenService: TokenService,
    private currentEmployee: CurrentEmployeeService,
    private http: HttpClient,
    private snackBar: MatSnackBar
  ) {
    this.form = this.fb.group({
      leaveType: ['Casual', Validators.required],
      startDate: ['', Validators.required],
      endDate: ['', Validators.required],
      reason: ['', [Validators.required, Validators.minLength(10)]]
    });
  }

  ngOnInit(): void {
    this.setDefaultBalances();
    this.loadLeaveTypes();
    this.resolveEmployee();

    this.form.valueChanges.subscribe(() => {
      this.validateDateOrder();
      this.calculateDays();
    });
  }

  private loadLeaveTypes(): void {
    this.leaveService.getLeaveTypes().subscribe({
      next: types => {
        if (types?.length) this.leaveTypes.set(types);
      },
      error: () => this.showError('Could not load leave types.')
    });
  }

  private resolveEmployee(): void {
    const email = this.tokenService.getEmail();
    this.employeeEmail = email;

    // Use the shared cached profile — no extra HTTP call
    this.currentEmployee.load();
    const profile = this.currentEmployee.profile();

    if (profile && profile !== 'loading') {
      this.employeeId = (profile as any).id ?? '';
      if (this.employeeId) { this.loadBalances(); return; }
    }

    if (profile === null) {
      // Not hired — fall back to name search
      this.resolveEmployeeByName();
      return;
    }

    // Still loading — wait briefly then check again
    const waitAndCheck = () => {
      if (!this.currentEmployee.resolved()) {
        setTimeout(waitAndCheck, 100);
        return;
      }
      const p = this.currentEmployee.profile();
      if (p && p !== 'loading') {
        this.employeeId = (p as any).id ?? '';
        if (this.employeeId) { this.loadBalances(); return; }
      }
      this.resolveEmployeeByName();
    };
    waitAndCheck();
  }

  private blockCandidateAccess(): void {
    this.employeeId = '';
    this.form.disable();
    this.showError('Leave can be applied only after you are hired and HR creates your employee profile.');
  }

  private resolveEmployeeByName(): void {
    const decoded = this.tokenService.getDecodedToken();
    const firstName = decoded?.firstName ?? '';
    const lastName = decoded?.lastName ?? '';
    const expectedName = `${firstName} ${lastName}`.trim().toLowerCase();
    const search = firstName || lastName;

    if (!search) {
      // No employee profile found — block submission
      this.employeeId = '';
      this.showError('Your employee profile was not found. Please contact HR to create your employee profile before applying for leave.');
      return;
    }

    this.http.get<any>(`${environment.apiUrl}/api/v1/employees?search=${encodeURIComponent(search)}&pageSize=50`)
      .subscribe({
        next: (r: any) => {
          const items: any[] = r?.data?.items ?? r?.data ?? (Array.isArray(r) ? r : []);
          const emp = items.find((e: any) => {
            const fullName = (e.fullName ?? `${e.firstName ?? ''} ${e.lastName ?? ''}`).trim().toLowerCase();
            return fullName === expectedName;
          }) ?? (items.length === 1 ? items[0] : null);

          if (emp) {
            this.employeeId = emp.id;
            this.loadBalances();
          } else {
            // No employee profile found — block submission
            this.employeeId = '';
            this.showError('Your employee profile was not found. Please contact HR to create your employee profile before applying for leave.');
          }
        },
        error: () => {
          this.employeeId = '';
          this.showError('Could not load employee profile. Please contact HR.');
        }
      });
  }

  private loadBalances(): void {
    if (!this.employeeId) return;
    this.leaveService.getBalances(this.employeeId).subscribe({
      next: (r: any) => {
        const list: LeaveBalance[] = Array.isArray(r) ? r : (r?.value ?? r?.data ?? []);
        this.balances.set(list.length > 0 ? list : this.defaultBalances());
      },
      error: () => {
        this.setDefaultBalances();
        this.showError('Could not load current leave balance.');
      }
    });
  }

  private calculateDays(): void {
    const start = this.form.get('startDate')?.value;
    const end = this.form.get('endDate')?.value;
    if (!start || !end || this.form.hasError('dateOrder')) {
      this.calculatedDays.set(null);
      return;
    }

    const from = this.toDateOnly(start);
    const to = this.toDateOnly(end);
    this.leaveService.calculateDays(from, to).subscribe({
      next: result => this.calculatedDays.set(result.workingDays),
      error: () => this.calculatedDays.set(this.countWorkingDays(start, end))
    });
  }

  private validateDateOrder(): void {
    const start = this.form.get('startDate')?.value;
    const end = this.form.get('endDate')?.value;
    const hasDateError = start && end && new Date(end) < new Date(start);
    this.form.setErrors(hasDateError ? { dateOrder: true } : null);
  }

  getBalance(type: string): number {
    return this.balances().find(b => b.leaveType === type)?.remainingDays ?? 0;
  }

  getLeaveIcon(type: string): string {
    const map: Record<string, string> = {
      Sick: 'local_hospital',
      Casual: 'beach_access',
      Earned: 'star',
      Unpaid: 'money_off',
      Maternity: 'child_friendly'
    };
    return map[type] ?? 'event_busy';
  }

  getBalanceClass(type: string): string {
    const map: Record<string, string> = {
      Sick: 'sick-card',
      Casual: 'casual-card',
      Earned: 'earned-card',
      Unpaid: 'unpaid-card',
      Maternity: 'maternity-card'
    };
    return map[type] ?? '';
  }

  submit(): void {
    if (!this.canSubmit()) return;
    if (!this.employeeId) {
      this.showError('Your employee profile was not found. Please contact HR to create your employee profile before applying for leave.');
      return;
    }

    this.loading.set(true);
    this.leaveService.apply({
      employeeId: this.employeeId,
      employeeEmail: this.employeeEmail,
      leaveType: this.form.value.leaveType,
      startDate: this.toDateOnly(this.form.value.startDate),
      endDate: this.toDateOnly(this.form.value.endDate),
      reason: this.form.value.reason
    }).subscribe({
      next: result => {
        this.snackBar.open(result.message || 'Leave applied successfully', 'Close', { duration: 3000 });
        this.form.reset({ leaveType: 'Casual' });
        this.calculatedDays.set(null);
        this.loading.set(false);
      },
      error: err => {
        this.showError(err.error?.message ?? 'Failed to apply leave.');
        this.loading.set(false);
      }
    });
  }

  canSubmit(): boolean {
    return this.form.valid && !this.loading() && (this.calculatedDays() ?? 0) > 0;
  }

  private toDateOnly(value: Date | string): string {
    const date = new Date(value);
    const year = date.getFullYear();
    const month = String(date.getMonth() + 1).padStart(2, '0');
    const day = String(date.getDate()).padStart(2, '0');
    return `${year}-${month}-${day}`;
  }

  private countWorkingDays(startValue: Date | string, endValue: Date | string): number {
    const start = new Date(startValue);
    const end = new Date(endValue);
    if (end < start) return 0;
    let days = 0;
    const cursor = new Date(start);
    while (cursor <= end) {
      const day = cursor.getDay();
      if (day !== 0 && day !== 6) days++;
      cursor.setDate(cursor.getDate() + 1);
    }
    return days;
  }

  private setDefaultBalances(): void {
    this.balances.set(this.defaultBalances());
  }

  private defaultBalances(): LeaveBalance[] {
    return [
      { leaveType: 'Sick', totalDays: 10, usedDays: 0, remainingDays: 10 },
      { leaveType: 'Casual', totalDays: 12, usedDays: 0, remainingDays: 12 },
      { leaveType: 'Earned', totalDays: 15, usedDays: 0, remainingDays: 15 },
      { leaveType: 'Unpaid', totalDays: 999, usedDays: 0, remainingDays: 999 }
    ];
  }

  private showError(message: string): void {
    this.snackBar.open(message, 'Close', { duration: 4000 });
  }
}
