import { Component, OnInit, signal } from '@angular/core';
import { FormBuilder, FormGroup, Validators } from '@angular/forms';
import { MatSnackBar } from '@angular/material/snack-bar';
import { catchError, of } from 'rxjs';
import { PayrollService, SalaryStructure } from '../../services/payroll.service';
import { HttpClient } from '@angular/common/http';
import { environment } from '../../../../environments/environment';
import { TokenService } from '../../../core/services/token.service';

interface EmployeeOption { id: string; label: string; code: string; }

@Component({
  selector: 'app-salary-structure',
  standalone: false,
  templateUrl: './salary-structure.component.html',
  styleUrls: ['./salary-structure.component.css']
})
export class SalaryStructureComponent implements OnInit {
  structureForm: FormGroup;
  assignForm: FormGroup;
  activeTab = 0;

  isSubmittingStructure = signal(false);
  isSubmittingAssignment = signal(false);
  loadingStructures = signal(false);
  loadingEmployees = signal(false);

  structures = signal<SalaryStructure[]>([]);
  employees  = signal<EmployeeOption[]>([]);

  // Only PayrollAdmin and SystemAdmin can create structures or assign salaries
  readonly canManageSalary: boolean;

  constructor(
    private fb: FormBuilder,
    private payrollService: PayrollService,
    private http: HttpClient,
    private snackBar: MatSnackBar,
    private tokenService: TokenService
  ) {
    const roles = this.tokenService.getRoles();
    this.canManageSalary = roles.some(r => ['PayrollAdmin', 'SystemAdmin'].includes(r));
    this.structureForm = this.fb.group({
      name:          ['', Validators.required],
      description:   [''],
      gradeId:       ['00000000-0000-0000-0000-000000000001'],
      effectiveFrom: ['', Validators.required]
    });

    this.assignForm = this.fb.group({
      employeeId:    ['', Validators.required],
      structureId:   ['', Validators.required],
      ctc:           ['', [Validators.required, Validators.min(1)]],
      effectiveFrom: ['', Validators.required],
      revisionReason:['']
    });
  }

  ngOnInit(): void {
    this.loadStructures();
    this.loadEmployees();
  }

  private loadStructures(): void {
    this.loadingStructures.set(true);
    this.payrollService.getStructures()
      .pipe(catchError(() => of([])))
      .subscribe(list => {
        this.structures.set(list);
        this.loadingStructures.set(false);
      });
  }

  private loadEmployees(): void {
    this.loadingEmployees.set(true);
    this.http.get<any>(`${environment.apiUrl}/api/v1/employees?pageSize=500`)
      .pipe(catchError(() => of(null)))
      .subscribe(res => {
        const raw: any[] = res?.data?.items ?? res?.data ?? (Array.isArray(res) ? res : []);
        this.employees.set(raw.map(e => ({
          id:    e.id,
          code:  e.employeeCode ?? '',
          label: `${e.fullName ?? e.firstName + ' ' + e.lastName} (${e.employeeCode ?? e.id})`
        })));
        this.loadingEmployees.set(false);
      });
  }

  createStructure(): void {
    if (this.structureForm.invalid || this.isSubmittingStructure()) return;
    this.isSubmittingStructure.set(true);

    const v = this.structureForm.value;
    const body = {
      name:          v.name,
      description:   v.description ?? '',
      gradeId:       v.gradeId ?? '00000000-0000-0000-0000-000000000001',
      effectiveFrom: new Date(v.effectiveFrom).toISOString()
    };

    this.payrollService.createStructure(body).subscribe({
      next: id => {
        this.snackBar.open(`Structure created successfully`, 'Close', { duration: 3000 });
        this.structureForm.reset({ gradeId: '00000000-0000-0000-0000-000000000001' });
        this.loadStructures();
        this.isSubmittingStructure.set(false);
      },
      error: err => {
        this.snackBar.open(err.error?.message ?? 'Failed to create structure', 'Close', { duration: 3000 });
        this.isSubmittingStructure.set(false);
      }
    });
  }

  assignSalary(): void {
    if (this.assignForm.invalid || this.isSubmittingAssignment()) return;
    this.isSubmittingAssignment.set(true);

    const v = this.assignForm.value;
    const payload = {
      employeeId:     v.employeeId,
      structureId:    v.structureId,
      ctc:            Number(v.ctc),
      effectiveFrom:  new Date(v.effectiveFrom).toISOString(),
      revisionReason: v.revisionReason || null
    };

    this.payrollService.assignSalary(payload.employeeId, payload).subscribe({
      next: () => {
        this.snackBar.open('Salary assigned successfully', 'Close', { duration: 3000 });
        this.assignForm.reset();
        this.isSubmittingAssignment.set(false);
      },
      error: err => {
        this.snackBar.open(err.error?.message ?? 'Failed to assign salary', 'Close', { duration: 3000 });
        this.isSubmittingAssignment.set(false);
      }
    });
  }
}
