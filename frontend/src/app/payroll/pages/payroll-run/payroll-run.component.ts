import { AfterViewInit, Component, Inject, OnDestroy, OnInit, signal, computed } from '@angular/core';
import { FormBuilder, FormGroup, Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialog } from '@angular/material/dialog';
import { MatSnackBar } from '@angular/material/snack-bar';
import { Subscription } from 'rxjs';
import { PayrollDetail, PayrollService, PayrollRun } from '../../services/payroll.service';
import { TokenService } from '../../../core/services/token.service';

const EMPTY_GUID = '00000000-0000-0000-0000-000000000000';

// Workflow steps in order
const WORKFLOW_STEPS = [
  { key: 'Draft',              label: 'Initiated'       },
  { key: 'Computing',          label: 'Computing'       },
  { key: 'UnderReview',        label: 'Under Review'    },
  { key: 'ApprovedByHR',       label: 'HR Approved'     },
  { key: 'ApprovedByFinance',  label: 'Finance Approved'},
  { key: 'GeneratingPayslips', label: 'Generating'      },
  { key: 'Disbursed',          label: 'Disbursed'       }
];

@Component({
  selector: 'app-payroll-run',
  standalone: false,
  templateUrl: './payroll-run.component.html',
  styleUrls: ['./payroll-run.component.css']
})
export class PayrollRunComponent implements OnInit, AfterViewInit, OnDestroy {
  form: FormGroup;
  loading        = signal(false);
  detailsLoading = signal(false);
  runStatusMessage = signal('');
  hasExistingRunForSelectedPeriod = signal(false);

  private correlationIdValue = '';
  private payrollRunIdValue  = '';
  private retryCount = 0;
  private readonly MAX_RETRIES = 5;
  private readonly subscriptions = new Subscription();
  private retryTimerId: ReturnType<typeof setTimeout> | null = null;
  private initialPeriod = '';

  get correlationId(): string { return this.correlationIdValue; }

  runDetails: PayrollRun | null = null;
  displayedColumns = ['employee', 'grossSalary', 'lopDays', 'totalDeductions', 'netPay', 'actions'];
  workflowSteps = WORKFLOW_STEPS;

  // Role-based visibility
  readonly isAdmin          = computed(() => this.tokenService.getRoles().includes('SystemAdmin'));
  readonly isManager        = computed(() => this.tokenService.getRoles().some(r => ['Manager', 'SystemAdmin'].includes(r)));
  readonly isPayrollAdmin   = computed(() => this.tokenService.getRoles().some(r => ['PayrollAdmin', 'SystemAdmin'].includes(r)));
  readonly canInitiate      = computed(() => this.isPayrollAdmin());

  get showHrApprove():     boolean { return this.isManager()     && this.runStatus === 'UnderReview'; }
  get showFinanceApprove():boolean { return this.isPayrollAdmin() && this.runStatus === 'ApprovedByHR'; }
  get showRejectHR():      boolean { return this.isManager()     && this.runStatus === 'UnderReview'; }
  get showRejectFinance(): boolean { return this.isPayrollAdmin() && this.runStatus === 'ApprovedByHR'; }

  get runStatus(): string { return this.runDetails?.status ?? ''; }

  get currentStepIndex(): number {
    const idx = WORKFLOW_STEPS.findIndex(s => s.key === this.runStatus);
    return idx >= 0 ? idx : 0;
  }

  get statusColor(): string {
    const map: Record<string, string> = {
      Draft: '#64748b', Computing: '#f59e0b', UnderReview: '#3b82f6',
      ApprovedByHR: '#8b5cf6', ApprovedByFinance: '#06b6d4',
      GeneratingPayslips: '#f97316', Disbursed: '#22c55e', Cancelled: '#ef4444'
    };
    return map[this.runStatus] ?? '#64748b';
  }

  constructor(
    private fb: FormBuilder,
    private payrollService: PayrollService,
    private tokenService: TokenService,
    private snackBar: MatSnackBar,
    private dialog: MatDialog
  ) {
    this.form = this.fb.group({
      period:   ['', Validators.required],
      payGroup: ['All']
    });
  }

  ngOnInit(): void {
    const now = new Date();
    const period = `${String(now.getMonth() + 1).padStart(2, '0')}-${now.getFullYear()}`;
    this.initialPeriod = period;
    this.form.patchValue({ period });
    // When period changes, auto-load the run for that period
    this.subscriptions.add(
      this.form.get('period')!.valueChanges.subscribe(val => {
        if (val && val.match(/^\d{2}-\d{4}$/)) {
          this.runDetails = null;
          this.correlationIdValue = '';
          this.payrollRunIdValue = '';
          this.loadLatestRunForPeriod(val);
        }
        this.updateExistingRunFlag();
      })
    );
  }

  ngAfterViewInit(): void {
    setTimeout(() => this.loadLatestRunForPeriod(this.initialPeriod), 0);
  }

  ngOnDestroy(): void {
    if (this.retryTimerId) clearTimeout(this.retryTimerId);
    this.subscriptions.unsubscribe();
  }

  private loadLatestRunForPeriod(period: string): void {
    const sub = this.payrollService.getRunsByPeriod(period).subscribe({
      next: runs => {
        // Backend now returns only the single current active run (non-cancelled)
        const current = runs?.[0];
        if (current && this.isValidId(current.runId)) {
          setTimeout(() => {
            this.payrollRunIdValue  = current.runId;
            this.correlationIdValue = current.runId;
            this.runDetails = current;
            this.runStatusMessage.set('');
            this.updateExistingRunFlag();
          }, 0);
        } else {
          // No run for this period yet
          this.runDetails = null;
          this.correlationIdValue = '';
          this.payrollRunIdValue = '';
          this.runStatusMessage.set('');
          this.updateExistingRunFlag();
        }
      },
      error: () => {}
    });
    this.subscriptions.add(sub);
  }

  private isValidId(id: string | null | undefined): boolean {
    return !!id && id !== EMPTY_GUID && id.length === 36;
  }

  initiateRun(): void {
    if (this.form.invalid) return;
    this.loading.set(true);
    this.retryCount = 0;
    const sub = this.payrollService.initiateRun(this.form.value).subscribe({
      next: res => {
        const runId  = this.isValidId(res.payrollRunId)  ? res.payrollRunId  : null;
        const corrId = this.isValidId(res.correlationId) ? res.correlationId : null;
        setTimeout(() => {
          this.correlationIdValue = corrId ?? '';
          this.payrollRunIdValue  = runId ?? corrId ?? '';
        }, 0);
        this.snackBar.open(res.message || 'Payroll run initiated', 'Close', { duration: 4000 });
        this.loading.set(false);
        const detailId = runId ?? corrId ?? '';
        if (this.isValidId(detailId)) {
          this.runStatusMessage.set('Computation started. Loading details…');
          setTimeout(() => this.loadDetails(), 2000);
        }
      },
      error: err => {
        this.snackBar.open(err.error?.message ?? 'Failed to initiate run', 'Close', { duration: 3000 });
        this.loading.set(false);
      }
    });
    this.subscriptions.add(sub);
  }

  approveHR(): void {
    if (!this.isValidId(this.correlationIdValue)) return;
    const sub = this.payrollService.approveHR(this.correlationIdValue).subscribe({
      next: r => {
        this.snackBar.open(r.message, 'Close', { duration: 3000 });
        setTimeout(() => this.loadDetails(), 1500);
      },
      error: err => this.snackBar.open(err.error?.message ?? 'Failed', 'Close', { duration: 3000 })
    });
    this.subscriptions.add(sub);
  }

  rejectHR(): void {
    const reason = prompt('Reason for rejection:');
    if (!reason) return;
    const sub = this.payrollService.rejectHR(this.correlationIdValue, reason).subscribe({
      next: r => {
        this.snackBar.open(r.message, 'Close', { duration: 3000 });
        setTimeout(() => this.loadDetails(), 1500);
      },
      error: err => this.snackBar.open(err.error?.message ?? 'Failed', 'Close', { duration: 3000 })
    });
    this.subscriptions.add(sub);
  }

  approveFinance(): void {
    if (!this.isValidId(this.correlationIdValue)) return;
    const sub = this.payrollService.approveFinance(this.correlationIdValue).subscribe({
      next: r => {
        this.snackBar.open(r.message, 'Close', { duration: 3000 });
        setTimeout(() => this.loadDetails(), 1500);
      },
      error: err => this.snackBar.open(err.error?.message ?? 'Failed', 'Close', { duration: 3000 })
    });
    this.subscriptions.add(sub);
  }

  rejectFinance(): void {
    const reason = prompt('Reason for rejection:');
    if (!reason) return;
    const sub = this.payrollService.rejectFinance(this.correlationIdValue, reason).subscribe({
      next: r => {
        this.snackBar.open(r.message, 'Close', { duration: 3000 });
        setTimeout(() => this.loadDetails(), 1500);
      },
      error: err => this.snackBar.open(err.error?.message ?? 'Failed', 'Close', { duration: 3000 })
    });
    this.subscriptions.add(sub);
  }

  viewDetail(detail: PayrollDetail): void {
    this.dialog.open(PayrollDetailDialogComponent, { width: '520px', data: detail });
  }

  loadDetails(): void {
    const id = this.payrollRunIdValue || this.correlationIdValue;
    if (!this.isValidId(id)) {
      this.runStatusMessage.set('No valid run ID. Please initiate a payroll run first.');
      return;
    }
    this.detailsLoading.set(true);
    const sub = this.payrollService.getRunDetails(id).subscribe({
      next: r => {
        // 202 Accepted — still computing
        if (r?.message && !r?.details && !r?.employees) {
          this.runStatusMessage.set(`${r.message} (State: ${r.currentState ?? 'Computing'})`);
          this.detailsLoading.set(false);
          if (this.retryCount < this.MAX_RETRIES) {
            this.retryCount++;
            const delay = Math.min(3000 * this.retryCount, 15000);
            this.retryTimerId = setTimeout(() => this.loadDetails(), delay);
          } else {
            this.runStatusMessage.set('Computation is taking longer than expected. Click "Refresh" to check again.');
          }
          return;
        }
        this.retryCount = 0;
        this.runDetails = r;
        this.runStatusMessage.set('');
        this.detailsLoading.set(false);
        this.updateExistingRunFlag();
      },
      error: err => {
        this.detailsLoading.set(false);
        const msg = err.error?.message ?? err.message ?? 'Could not load payroll details.';
        this.runStatusMessage.set(msg);
        this.snackBar.open(msg, 'Close', { duration: 4000 });
      }
    });
    this.subscriptions.add(sub);
  }

  private updateExistingRunFlag(): void {
    const selectedPeriod = this.form.get('period')?.value;
    this.hasExistingRunForSelectedPeriod.set(
      !!this.runDetails && this.runDetails.period === selectedPeriod
    );
  }
}

@Component({
  selector: 'app-payroll-detail-dialog',
  standalone: false,
  template: `
    <h2 mat-dialog-title>Payroll Breakdown</h2>
    <mat-dialog-content>
      <div class="detail-header">
        <div class="dialog-name">{{ data.employeeName || data.employeeFullName || 'Employee' }}</div>
        <div class="dialog-code">{{ data.employeeCode }}</div>
      </div>
      <div class="detail-grid">
        <div class="detail-label">Gross Salary</div>
        <div class="detail-value">{{ data.grossSalary | currencyInr }}</div>
        <div class="detail-label">LOP Days</div>
        <div class="detail-value">{{ data.lopDays }}</div>
        <div class="detail-label">PF (Employee)</div>
        <div class="detail-value">{{ data.pfEmployee | currencyInr }}</div>
        <div class="detail-label">PF (Employer)</div>
        <div class="detail-value">{{ (data.pfEmployer || 0) | currencyInr }}</div>
        <div class="detail-label">ESI (Employee)</div>
        <div class="detail-value">{{ (data.esiEmployee || 0) | currencyInr }}</div>
        <div class="detail-label">ESI (Employer)</div>
        <div class="detail-value">{{ (data.esiEmployer || 0) | currencyInr }}</div>
        <div class="detail-label">TDS</div>
        <div class="detail-value">{{ data.tds | currencyInr }}</div>
        <div class="detail-label">Total Deductions</div>
        <div class="detail-value">{{ data.totalDeductions | currencyInr }}</div>
        <div class="detail-label net-label">Net Pay</div>
        <div class="detail-value net-value">{{ data.netPay | currencyInr }}</div>
      </div>
      <div class="payslip-row" *ngIf="data.payslipUrl">
        <a [href]="data.payslipUrl" target="_blank" class="payslip-link">
          <span class="material-icons">picture_as_pdf</span> View Payslip
        </a>
      </div>
    </mat-dialog-content>
    <mat-dialog-actions align="end">
      <button mat-flat-button color="primary" mat-dialog-close>Close</button>
    </mat-dialog-actions>
  `,
  styles: [`
    .detail-header { margin-bottom: 16px; }
    .dialog-name { font-size: 17px; font-weight: 700; color: #0f172a; }
    .dialog-code { font-size: 12px; color: #64748b; margin-top: 2px; }
    .detail-grid { display: grid; grid-template-columns: 160px 1fr; gap: 10px 16px; }
    .detail-label { color: #64748b; font-size: 13px; display: flex; align-items: center; }
    .detail-value { color: #0f172a; font-size: 13px; font-weight: 500; }
    .net-label { font-weight: 700; color: #0f172a; }
    .net-value { font-weight: 800; color: #1976d2; font-size: 15px; }
    .payslip-row { margin-top: 16px; padding-top: 12px; border-top: 1px solid #e2e8f0; }
    .payslip-link { display: inline-flex; align-items: center; gap: 6px; color: #1976d2; font-weight: 600; text-decoration: none; font-size: 14px; }
    .payslip-link:hover { text-decoration: underline; }
  `]
})
export class PayrollDetailDialogComponent {
  constructor(@Inject(MAT_DIALOG_DATA) public data: PayrollDetail) {}
}
