import { Component, OnInit, signal, ChangeDetectorRef } from '@angular/core';
import { FormBuilder, FormGroup, Validators } from '@angular/forms';
import { MatSnackBar } from '@angular/material/snack-bar';
import { finalize } from 'rxjs';
import { RecruitmentService } from '../../services/recruitment.service';
import { JobRequisition } from '../../models/recruitment.models';
import { TokenService } from '../../../core/services/token.service';

@Component({
  selector: 'app-requisitions',
  standalone: false,
  templateUrl: './requisitions.component.html',
  styleUrls: ['./requisitions.component.css']
})
export class RequisitionsComponent implements OnInit {
  requisitions: JobRequisition[] = [];
  loading = signal(false);
  showForm = false;
  form: FormGroup;

  readonly isSystemAdmin: boolean;
  readonly canCreate: boolean;

  constructor(
    private fb: FormBuilder,
    private service: RecruitmentService,
    private tokenService: TokenService,
    private snackBar: MatSnackBar,
    private cdr: ChangeDetectorRef
  ) {
    const roles = this.tokenService.getRoles();
    this.isSystemAdmin = roles.includes('SystemAdmin');
    this.canCreate = roles.some(r => ['Manager', 'RecruitmentManager', 'SystemAdmin'].includes(r));

    this.form = this.fb.group({
      title:             ['', Validators.required],
      departmentId:      ['00000000-0000-0000-0000-000000000001', Validators.required],
      reportingManagerId:['00000000-0000-0000-0000-000000000001', Validators.required],
      ctcRangeLow:       ['', [Validators.required, Validators.min(0)]],
      ctcRangeHigh:      ['', [Validators.required, Validators.min(0)]],
      headCount:         [1,  [Validators.required, Validators.min(1)]],
      description:       [''],
      requiredSkills:    ['']
    });
  }

  ngOnInit(): void { this.load(); }

  load(): void {
    this.loading.set(true);
    this.service.getRequisitions().pipe(
      finalize(() => { this.loading.set(false); this.cdr.markForCheck(); })
    ).subscribe({
      next: r => {
        this.requisitions = Array.isArray(r) ? r : (r as any).data ?? [];
        this.cdr.markForCheck();
      },
      error: err => this.snackBar.open(err.error?.message ?? 'Failed to load requisitions', 'Close', { duration: 3000 })
    });
  }

  submit(): void {
    if (this.form.invalid) return;
    this.loading.set(true);
    this.service.createRequisition(this.form.value).pipe(
      finalize(() => { this.loading.set(false); this.cdr.markForCheck(); })
    ).subscribe({
      next: r => {
        this.snackBar.open(`Requisition "${r.title}" submitted for approval`, 'Close', { duration: 3000 });
        this.showForm = false;
        this.form.reset({ departmentId: '00000000-0000-0000-0000-000000000001', reportingManagerId: '00000000-0000-0000-0000-000000000001', headCount: 1 });
        this.load();
      },
      error: err => this.snackBar.open(err.error?.message ?? 'Failed', 'Close', { duration: 3000 })
    });
  }

  approve(id: string): void {
    this.service.approveRequisition(id, true).subscribe({
      next: () => { this.snackBar.open('Requisition approved', 'Close', { duration: 3000 }); this.load(); },
      error: err => this.snackBar.open(err.error?.message ?? 'Failed to approve', 'Close', { duration: 3000 })
    });
  }

  reject(id: string): void {
    const reason = prompt('Reason for rejection:');
    if (!reason) return;
    this.service.approveRequisition(id, false, reason).subscribe({
      next: () => { this.snackBar.open('Requisition rejected', 'Close', { duration: 3000 }); this.load(); },
      error: err => this.snackBar.open(err.error?.message ?? 'Failed to reject', 'Close', { duration: 3000 })
    });
  }

  canApprove(req: JobRequisition): boolean {
    return this.isSystemAdmin && req.status === 'Pending';
  }

  getStatusClass(status: string): string {
    const map: Record<string, string> = {
      Pending:  'status-pending',
      Approved: 'status-approved',
      Rejected: 'status-rejected',
      Closed:   'status-rejected'
    };
    return map[status] ?? '';
  }
}
