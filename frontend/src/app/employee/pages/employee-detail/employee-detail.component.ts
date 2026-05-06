import { Component, OnInit, ChangeDetectorRef } from '@angular/core';
import { HttpErrorResponse } from '@angular/common/http';
import { ActivatedRoute, Router } from '@angular/router';
import { FormArray, FormBuilder, FormGroup, Validators } from '@angular/forms';
import { MatSnackBar } from '@angular/material/snack-bar';
import { MatDialog } from '@angular/material/dialog';
import { of } from 'rxjs';
import { catchError } from 'rxjs/operators';
import { EmployeeService } from '../../services/employee.service';
import { Employee, EmergencyContact } from '../../models/employee.model';
import { ConfirmDialogComponent } from '../../../shared/components/confirm-dialog/confirm-dialog.component';
import { SharedModule } from '../../../shared/shared.module';
import { TokenService } from '../../../core/services/token.service';

type SectionKey = 'personal' | 'employment' | 'emergency';

@Component({
  selector: 'app-employee-detail',
  standalone: true,
  imports: [SharedModule],
  templateUrl: './employee-detail.component.html',
  styleUrls: ['./employee-detail.component.css']
})
export class EmployeeDetailComponent implements OnInit {
  employee: Employee | null = null;
  form: FormGroup;
  loading = true;
  saving = false;
  notFound = false;
  serverError = false;
  editSection: SectionKey | null = null;
  isSelfProfile = false;
  private employeeId = '';

  statusOptions = ['Active', 'Probation', 'NoticePeriod', 'Suspended', 'Resigned', 'Terminated', 'Alumni'];

  constructor(
    private route: ActivatedRoute,
    private router: Router,
    private fb: FormBuilder,
    private employeeService: EmployeeService,
    private tokenService: TokenService,
    private snackBar: MatSnackBar,
    private dialog: MatDialog,
    private cdr: ChangeDetectorRef
  ) {
    this.form = this.fb.group({
      firstName: ['', Validators.required],
      lastName: ['', Validators.required],
      email: ['', Validators.email],
      phone: [''],
      dateOfBirth: [''],
      gender: [''],
      personalEmail: [''],
      address: [''],
      city: [''],
      state: [''],
      pinCode: [''],
      profilePictureUrl: [''],
      employeeCode: [''],
      department: [''],
      designation: [''],
      employmentType: [''],
      branch: [''],
      costCenter: [''],
      joiningDate: [''],
      status: [''],
      emergencyContacts: this.fb.array([])
    });
  }

  ngOnInit(): void {
    this.isSelfProfile = this.route.snapshot.data['self'] === true;
    const id = this.route.snapshot.paramMap.get('id');
    if (!this.isSelfProfile && !id) { this.router.navigate(['/employees']); return; }

    this.employeeId = id ?? '';
    this.loadEmployee();
  }

  get isAdmin(): boolean {
    return !this.isSelfProfile && this.tokenService.getRoles().some(r =>
      ['SystemAdmin', 'Manager'].includes(r)
    );
  }

  // Salary tab visible to PayrollAdmin, Manager, SystemAdmin, and the employee themselves
  get canViewSalary(): boolean {
    const roles = this.tokenService.getRoles();
    return roles.some(r => ['PayrollAdmin', 'Manager', 'SystemAdmin'].includes(r)) || this.isSelfProfile;
  }

  get emergencyContacts(): FormArray {
    return this.form.get('emergencyContacts') as FormArray;
  }

  loadEmployee(): void {
    this.loading = true;
    this.notFound = false;
    this.serverError = false;
    this.employee = null;

    const profile$ = this.isSelfProfile
      ? this.employeeService.getMe()
      : this.employeeService.getById(this.employeeId);

    profile$.subscribe({
      next: (r: any) => {
        const employee = r?.data ?? r;
        this.employeeId = employee.id;
        const canLoadSalary = !this.isSelfProfile || this.tokenService.getRoles().some(r => ['PayrollAdmin', 'Manager', 'SystemAdmin', 'Employee'].includes(r));
        const salary$ = canLoadSalary
          ? this.employeeService.getSalarySummary(employee.id).pipe(catchError(() => of(null)))
          : of(null);

        salary$.subscribe(salary => {
          const mergedEmployee = { ...employee, salary };
          this.employee = mergedEmployee;
          this.patchForm(mergedEmployee);
          this.loading = false;
          setTimeout(() => this.cdr.detectChanges(), 0);
        });
      },
      error: (err: HttpErrorResponse) => {
        this.notFound = err.status === 404;
        this.serverError = !this.notFound;
        this.snackBar.open(
          this.notFound ? 'Employee not found' : 'Unable to load employee profile. Please try again.',
          'Close',
          { duration: 3000 }
        );
        this.loading = false;
        setTimeout(() => this.cdr.detectChanges(), 0);
      }
    });
  }

  startEdit(section: SectionKey): void {
    this.editSection = section;
  }

  cancelEdit(): void {
    if (this.employee) this.patchForm(this.employee);
    this.editSection = null;
  }

  save(): void {
    if (!this.employee || this.form.invalid) return;
    this.saving = true;

    const raw = this.form.getRawValue();
    const payload = this.isSelfProfile
      ? {
          phone: raw.phone,
          personalEmail: raw.personalEmail,
          address: raw.address,
          city: raw.city,
          state: raw.state,
          pinCode: raw.pinCode,
          profilePictureUrl: raw.profilePictureUrl,
          emergencyContacts: raw.emergencyContacts
        }
      : {
          ...raw,
          dateOfBirth: this.toIsoOrNull(raw.dateOfBirth),
          probationEndDate: this.employee.probationEndDate,
          confirmationDate: this.employee.confirmationDate,
          reportingManagerId: this.employee.reportingManagerId,
          governmentIdType: this.employee.governmentIdType
        };

    const request$ = this.isSelfProfile
      ? this.employeeService.updateMe(payload)
      : this.employeeService.update(this.employee.id, payload as any);

    request$.subscribe({
      next: () => {
        this.snackBar.open('Profile updated', 'Close', { duration: 3000 });
        this.saving = false;
        this.editSection = null;
        this.loadEmployee();
      },
      error: err => {
        this.snackBar.open(err.error?.message ?? 'Failed to update profile', 'Close', { duration: 3000 });
        this.saving = false;
      }
    });
  }

  addEmergencyContact(): void {
    this.emergencyContacts.push(this.contactGroup());
    this.editSection = 'emergency';
  }

  removeEmergencyContact(index: number): void {
    this.emergencyContacts.removeAt(index);
  }

  updateStatus(status: string): void {
    if (!this.employee || this.isSelfProfile) return;
    const ref = this.dialog.open(ConfirmDialogComponent, {
      data: { title: 'Update Status', message: `Change status to "${status}"?`, confirmText: 'Update' }
    });
    ref.afterClosed().subscribe(confirmed => {
      if (!confirmed || !this.employee) return;
      this.employeeService.updateStatus(this.employee.id, status).subscribe({
        next: () => {
          this.employee!.status = status;
          this.form.patchValue({ status });
          this.snackBar.open('Status updated', 'Close', { duration: 3000 });
        },
        error: err => this.snackBar.open(err.error?.message ?? 'Failed', 'Close', { duration: 3000 })
      });
    });
  }

  canEdit(section: SectionKey): boolean {
    if (this.isAdmin) return true;
    return this.isSelfProfile && ['personal', 'emergency'].includes(section);
  }

  isLocked(field: string): boolean {
    if (this.isAdmin) return false;
    return this.isSelfProfile && !['phone', 'personalEmail', 'address', 'city', 'state', 'pinCode', 'profilePictureUrl'].includes(field);
  }

  getStatusClass(status: string): string {
    const map: Record<string, string> = {
      Active: 'status-active', Probation: 'status-probation',
      NoticePeriod: 'status-notice', Resigned: 'status-resigned', Terminated: 'status-terminated'
    };
    return map[status] ?? '';
  }

  back(): void {
    this.router.navigate([this.isSelfProfile ? '/dashboard/employee' : '/employees']);
  }

  private patchForm(employee: Employee): void {
    this.form.patchValue({
      ...employee,
      dateOfBirth: this.toDateInput(employee.dateOfBirth),
      joiningDate: this.toDateInput(employee.joiningDate)
    });
    this.emergencyContacts.clear();
    for (const contact of employee.emergencyContacts ?? []) {
      this.emergencyContacts.push(this.contactGroup(contact));
    }
  }

  private contactGroup(contact?: EmergencyContact): FormGroup {
    return this.fb.group({
      id: [contact?.id ?? ''],
      fullName: [contact?.fullName ?? ''],
      relationship: [contact?.relationship ?? ''],
      phone: [contact?.phone ?? ''],
      email: [contact?.email ?? ''],
      isPrimary: [contact?.isPrimary ?? false]
    });
  }

  private toDateInput(value?: string): string {
    if (!value) return '';
    return value.slice(0, 10);
  }

  private toIsoOrNull(value?: string): string | null {
    return value ? new Date(value).toISOString() : null;
  }
}
