import { Injectable, signal, computed } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { catchError, of } from 'rxjs';
import { TokenService } from './token.service';
import { Employee } from '../../employee/models/employee.model';
import { environment } from '../../../environments/environment';

@Injectable({ providedIn: 'root' })
export class CurrentEmployeeService {
  private _profile = signal<Employee | null | 'loading'>('loading');
  private _fetched = false;

  readonly profile = computed(() => this._profile());
  readonly resolved = computed(() => this._profile() !== 'loading');
  readonly isHiredEmployee = computed(() => {
    const p = this._profile();
    return p !== null && p !== 'loading';
  });

  constructor(
    private http: HttpClient,
    private tokenService: TokenService
  ) {}

  load(): void {
    if (this._fetched) return;
    this._fetched = true;

    const email = this.tokenService.getEmail();
    const roles = this.tokenService.getRoles();

    if (!email || !roles.includes('Employee')) {
      this.setProfile(null);
      return;
    }

    this.http
      .get<any>(`${environment.apiUrl}/api/v1/employees/me`)
      .pipe(catchError(() => of({ _fallback: true })))
      .subscribe(res => {
        if ((res as any)?._fallback) {
          const decoded = this.tokenService.getDecodedToken();
          this.setProfile({
            id: decoded?.sub ?? '',
            email,
            fullName: decoded ? `${decoded.firstName} ${decoded.lastName}`.trim() : email,
            employeeCode: '',
            status: 'Active'
          } as any);
          return;
        }

        const emp = res?.data ?? null;
        const isMatch = emp && (emp.email ?? '').toLowerCase() === email.toLowerCase();
        this.setProfile(isMatch ? emp : {
          id: '',
          email,
          fullName: email,
          employeeCode: '',
          status: 'Active'
        } as any);
      });
  }

  reset(): void {
    this._fetched = false;
    this.setProfile('loading');
  }

  private setProfile(profile: Employee | null | 'loading'): void {
    setTimeout(() => this._profile.set(profile), 0);
  }
}
