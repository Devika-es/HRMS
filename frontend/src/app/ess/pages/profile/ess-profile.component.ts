import { Component, OnInit, signal } from '@angular/core';
import { FormBuilder, FormGroup, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { MatSnackBar } from '@angular/material/snack-bar';
import { HttpClient } from '@angular/common/http';
import { catchError, finalize, of } from 'rxjs';
import { TokenService } from '../../../core/services/token.service';
import { CurrentEmployeeService } from '../../../core/services/current-employee.service';
import { EmployeeService } from '../../../employee/services/employee.service';
import { Employee } from '../../../employee/models/employee.model';
import { environment } from '../../../../environments/environment';

@Component({
  selector: 'app-ess-profile',
  standalone: false,
  templateUrl: './ess-profile.component.html',
  styleUrls: ['./ess-profile.component.css']
})
export class EssProfileComponent implements OnInit {
  form: FormGroup;
  loading  = signal(false);
  saving   = signal(false);
  employee = signal<Employee | null>(null);

  constructor(
    private fb: FormBuilder,
    private tokenService: TokenService,
    private currentEmployeeService: CurrentEmployeeService,
    private employeeService: EmployeeService,
    private http: HttpClient,
    private router: Router,
    private snackBar: MatSnackBar
  ) {
    this.form = this.fb.group({
      // Editable fields only
      personalEmail:        ['', Validators.email],
      phone:                [''],
      // Address group
      address:              [''],
      city:                 [''],
      state:                [''],
      pinCode:              [''],
      // Emergency contact
      ecName:               [''],
      ecRelationship:       [''],
      ecPhone:              ['']
    });
  }

  ngOnInit(): void {
    this.loading.set(true);
    this.currentEmployeeService.load();

    const wait = () => {
      if (!this.currentEmployeeService.resolved()) { setTimeout(wait, 50); return; }
      const p = this.currentEmployeeService.profile();
      if (p && p !== 'loading') {
        this.employee.set(p as Employee);
        this.patchForm(p as Employee);
        this.loading.set(false);
      } else {
        // Fallback: search by email
        const email = this.tokenService.getEmail();
        if (!email) { this.loading.set(false); return; }
        this.http.get<any>(`${environment.apiUrl}/api/v1/employees?search=${encodeURIComponent(email)}&pageSize=5`)
          .pipe(catchError(() => of(null)))
          .subscribe(res => {
            const items: any[] = res?.data?.items ?? res?.data ?? (Array.isArray(res) ? res : []);
            const emp = items.find((e: any) => (e.email ?? '').toLowerCase() === email.toLowerCase());
            if (emp) { this.employee.set(emp); this.patchForm(emp); }
            this.loading.set(false);
          });
      }
    };
    wait();
  }

  private patchForm(emp: Employee): void {
    this.form.patchValue({
      personalEmail:  emp.personalEmail ?? '',
      phone:          emp.phone ?? '',
      address:        emp.address ?? '',
      city:           emp.city ?? '',
      state:          emp.state ?? '',
      pinCode:        emp.pinCode ?? ''
    });
  }

  save(): void {
    if (this.form.invalid) return;
    const emp = this.employee();
    if (!emp?.id) {
      this.snackBar.open('Employee profile not found. Contact HR.', 'Close', { duration: 4000 });
      return;
    }

    this.saving.set(true);
    const v = this.form.value;

    // Build PATCH payload with only the 4 editable field groups
    const patch: any = {
      id:            emp.id,
      personalEmail: v.personalEmail || undefined,
      phone:         v.phone         || undefined,
      address:       v.address       || undefined,
      city:          v.city          || undefined,
      state:         v.state         || undefined,
      pinCode:       v.pinCode       || undefined
    };

    this.employeeService.update(emp.id, patch)
      .pipe(
        catchError(err => {
          this.snackBar.open(err?.error?.message ?? 'Failed to save profile.', 'Close', { duration: 4000 });
          return of(null);
        }),
        finalize(() => this.saving.set(false))
      )
      .subscribe(result => {
        if (result) {
          // Invalidate the cached profile so it reloads on next visit
          this.currentEmployeeService.reset();
          this.snackBar.open('Profile updated successfully.', 'Close', { duration: 3000 });
          this.router.navigate(['/dashboard']);
        }
      });
  }

  cancel(): void {
    this.router.navigate(['/dashboard']);
  }

  v(value: string | null | undefined): string {
    return value && String(value).trim() ? String(value) : '—';
  }

  get profileCompletion(): number {
    const emp = this.employee();
    if (!emp) return 0;
    const groups = [emp.personalEmail, emp.phone, emp.address, (emp as any).emergencyContactName];
    return Math.round(groups.filter(f => f && String(f).trim()).length / groups.length * 100);
  }
}
