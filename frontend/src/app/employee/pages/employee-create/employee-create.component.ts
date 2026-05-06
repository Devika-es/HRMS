import { Component, OnInit, signal, computed } from '@angular/core';
import { FormBuilder, FormGroup, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { MatSnackBar } from '@angular/material/snack-bar';
import { HttpClient } from '@angular/common/http';
import { EmployeeService } from '../../services/employee.service';
import { environment } from '../../../../environments/environment';

@Component({
  selector: 'app-employee-create',
  standalone: false,
  templateUrl: './employee-create.component.html',
  styleUrls: ['./employee-create.component.css']
})
export class EmployeeCreateComponent implements OnInit {
  currentStep = signal(0);
  loading = signal(false);
  managers = signal<any[]>([]);

  readonly steps = [
    'Personal Info',
    'Address',
    'Government IDs',
    'Employment Details',
    'Review & Submit'
  ];

  employmentTypes = ['Full-time', 'Part-time', 'Contract', 'Intern'];
  genders = ['Male', 'Female', 'Other', 'Prefer not to say'];
  departments = ['Engineering', 'HR', 'Finance', 'Sales', 'Marketing', 'Operations', 'Legal', 'Product', 'Design', 'Support'];
  govIdTypes = ['PAN', 'Aadhaar', 'SSN', 'NI', 'Passport'];

  // Step 1 — Personal Info
  step1: FormGroup;
  // Step 2 — Address
  step2: FormGroup;
  // Step 3 — Government IDs
  step3: FormGroup;
  // Step 4 — Employment Details
  step4: FormGroup;

  constructor(
    private fb: FormBuilder,
    private employeeService: EmployeeService,
    private http: HttpClient,
    private router: Router,
    private snackBar: MatSnackBar
  ) {
    this.step1 = this.fb.group({
      firstName:    ['', Validators.required],
      lastName:     ['', Validators.required],
      dateOfBirth:  [''],
      gender:       ['', Validators.required],
      nationality:  ['Indian'],
      personalEmail:['', Validators.email],
      phone:        ['', Validators.required],
      // Emergency contact
      ecName:       [''],
      ecRelationship: [''],
      ecPhone:      ['']
    });

    this.step2 = this.fb.group({
      address: [''],
      city:    [''],
      state:   [''],
      pinCode: ['']
    });

    this.step3 = this.fb.group({
      governmentIdType: [''],
      governmentId:     ['']  // masked in template, never logged
    });

    this.step4 = this.fb.group({
      email:              ['', [Validators.required, Validators.email]],
      designation:        ['', Validators.required],
      department:         ['', Validators.required],
      costCenter:         [''],
      branch:             ['', Validators.required],
      employmentType:     ['Full-time', Validators.required],
      reportingManagerId: ['', Validators.required],
      joiningDate:        ['', Validators.required],
      probationMonths:    ['']
    });
  }

  ngOnInit(): void {
    // Load all employees for the reporting manager dropdown
    this.http.get<any>(`${environment.apiUrl}/api/v1/employees?pageSize=500`).subscribe({
      next: (r: any) => {
        const items = r?.data?.items ?? r?.data ?? (Array.isArray(r) ? r : []);
        this.managers.set(items);
      },
      error: () => {}
    });
  }

  get activeForm(): FormGroup {
    return [this.step1, this.step2, this.step3, this.step4][this.currentStep()] ?? this.step4;
  }

  next(): void {
    if (this.currentStep() < this.steps.length - 1) {
      this.currentStep.update(s => s + 1);
    }
  }

  back(): void {
    if (this.currentStep() > 0) {
      this.currentStep.update(s => s - 1);
    }
  }

  canProceed(): boolean {
    if (this.currentStep() === this.steps.length - 1) return true; // review step
    return this.activeForm.valid;
  }

  getManagerName(id: string): string {
    const m = this.managers().find((m: any) => m.id === id);
    if (!m) return id;
    const name = m.fullName ?? `${m.firstName ?? ''} ${m.lastName ?? ''}`.trim();
    return m.employeeCode ? `${name} (${m.employeeCode})` : name;
  }

  submit(): void {
    if (this.step1.invalid || this.step4.invalid) {
      this.snackBar.open('Please fill all required fields', 'Close', { duration: 3000 });
      return;
    }

    this.loading.set(true);

    const s1 = this.step1.value;
    const s2 = this.step2.value;
    const s3 = this.step3.value;
    const s4 = this.step4.value;

    // Compute probation end date from months
    let probationEndDate: string | undefined;
    if (s4.probationMonths && s4.joiningDate) {
      const joining = new Date(s4.joiningDate);
      joining.setMonth(joining.getMonth() + Number(s4.probationMonths));
      probationEndDate = joining.toISOString();
    }

    const payload: any = {
      firstName:          s1.firstName,
      lastName:           s1.lastName,
      email:              s4.email,
      phone:              s1.phone,
      department:         s4.department,
      designation:        s4.designation,
      branch:             s4.branch,
      employmentType:     s4.employmentType,
      gender:             s1.gender,
      joiningDate:        new Date(s4.joiningDate).toISOString(),
      dateOfBirth:        s1.dateOfBirth ? new Date(s1.dateOfBirth).toISOString() : undefined,
      probationEndDate:   probationEndDate,
      reportingManagerId: s4.reportingManagerId || undefined,
      costCenter:         s4.costCenter || undefined,
      address:            s2.address || undefined,
      city:               s2.city || undefined,
      state:              s2.state || undefined,
      pinCode:            s2.pinCode || undefined,
      nationality:        s1.nationality || undefined,
      personalEmail:      s1.personalEmail || undefined,
      governmentId:       s3.governmentId || undefined,
      governmentIdType:   s3.governmentIdType || undefined
    };

    this.employeeService.create(payload).subscribe({
      next: result => {
        const code = result.data?.employeeCode ?? result.data?.id ?? '';
        this.snackBar.open(`Employee created: ${code}`, 'Close', { duration: 4000 });
        this.loading.set(false);
        if (result.data?.id) {
          this.router.navigate(['/employees', result.data.id]);
        } else {
          this.router.navigate(['/employees']);
        }
      },
      error: err => {
        this.snackBar.open(err.error?.message ?? 'Failed to create employee', 'Close', { duration: 4000 });
        this.loading.set(false);
      }
    });
  }

  cancel(): void {
    this.router.navigate(['/employees']);
  }
}
