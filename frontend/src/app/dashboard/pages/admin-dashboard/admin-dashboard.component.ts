import { Component, OnInit } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { forkJoin, of } from 'rxjs';
import { catchError, timeout } from 'rxjs/operators';
import { TokenService } from '../../../core/services/token.service';
import { environment } from '../../../../environments/environment';

export interface OverviewItem {
  label: string;
  percent: number;
  detail: string;
  gradient: string;
}

@Component({
  selector: 'app-admin-dashboard',
  standalone: false,
  templateUrl: './admin-dashboard.component.html',
  styleUrls: ['./admin-dashboard.component.css']
})
export class AdminDashboardComponent implements OnInit {
  userName = '';
  loadingOverview = false;
  totalEmployees = 0;
  openJobs = 0;
  pendingLeaves = 0;
  overview: OverviewItem[] = this.defaultOverview();

  constructor(private tokenService: TokenService, private http: HttpClient) {}

  ngOnInit(): void {
    this.userName = this.displayName(this.tokenService.getDecodedToken());
    this.loadData();
  }

  private loadData(): void {
    this.loadingOverview = true;
    forkJoin({
      employees: this.http.get<any>(`${environment.apiUrl}/api/v1/employees?pageSize=500`).pipe(timeout(6000), catchError(() => of(null))),
      jobs: this.http.get<any>(`${environment.apiUrl}/api/v1/recruitment/jobs`).pipe(timeout(6000), catchError(() => of(null))),
      leaves: this.http.get<any>(`${environment.apiUrl}/api/v1/Leave?status=Pending`).pipe(timeout(6000), catchError(() => of(null)))
    }).subscribe({
      next: ({ employees, jobs, leaves }) => {
        const empList = this.extractList(employees);
        const jobList = this.extractList(jobs);
        const leaveList = this.extractList(leaves);

        this.totalEmployees = empList.length;
        const activeEmps = empList.filter((e: any) => ['Active', 'Probation'].includes(e.status)).length;
        this.openJobs = jobList.filter((j: any) => j.status === 'Open').length;
        this.pendingLeaves = leaveList.filter((l: any) => (l.status ?? '').toLowerCase().includes('pending')).length || leaveList.length;

        const totalJobs = jobList.length;
        const salaryPct = this.totalEmployees > 0 ? Math.round((activeEmps / this.totalEmployees) * 100) : 0;
        const hiringPct = totalJobs > 0 ? Math.round(((totalJobs - this.openJobs) / totalJobs) * 100) : 0;

        this.overview = [
          {
            label: 'Active Employees',
            percent: this.totalEmployees > 0 ? Math.round((activeEmps / this.totalEmployees) * 100) : 0,
            detail: `${activeEmps} of ${this.totalEmployees} employees are active`,
            gradient: 'linear-gradient(90deg, #1e40af, #3b82f6)'
          },
          {
            label: 'Leave Queue',
            percent: this.pendingLeaves > 0 ? Math.min(100, this.pendingLeaves * 12) : 0,
            detail: this.pendingLeaves ? `${this.pendingLeaves} pending approval${this.pendingLeaves === 1 ? '' : 's'}` : 'No pending approvals',
            gradient: 'linear-gradient(90deg, #0f766e, #22c55e)'
          },
          {
            label: 'Hiring Pipeline',
            percent: hiringPct,
            detail: `${totalJobs - this.openJobs} of ${totalJobs} positions filled`,
            gradient: 'linear-gradient(90deg, #4f46e5, #60a5fa)'
          },
          {
            label: 'Salary Coverage',
            percent: salaryPct,
            detail: `${activeEmps} active employees ready for payroll`,
            gradient: 'linear-gradient(90deg, #7c3aed, #a78bfa)'
          }
        ];
        this.loadingOverview = false;
      },
      error: () => {
        this.loadingOverview = false;
      }
    });
  }

  get greeting(): string {
    const h = new Date().getHours();
    if (h < 12) return 'Good morning';
    if (h < 17) return 'Good afternoon';
    return 'Good evening';
  }

  get today(): string {
    return new Date().toLocaleDateString('en-IN', { weekday: 'long', day: 'numeric', month: 'long', year: 'numeric' });
  }

  get currentPeriod(): string {
    const now = new Date();
    return `${String(now.getMonth() + 1).padStart(2, '0')}-${now.getFullYear()}`;
  }

  private defaultOverview(): OverviewItem[] {
    return [
      { label: 'Active Employees', percent: 0, detail: 'Loading employee status', gradient: 'linear-gradient(90deg, #1e40af, #3b82f6)' },
      { label: 'Leave Queue', percent: 0, detail: 'Loading pending approvals', gradient: 'linear-gradient(90deg, #0f766e, #22c55e)' },
      { label: 'Hiring Pipeline', percent: 0, detail: 'Loading hiring status', gradient: 'linear-gradient(90deg, #4f46e5, #60a5fa)' },
      { label: 'Salary Coverage', percent: 0, detail: 'Loading payroll readiness', gradient: 'linear-gradient(90deg, #7c3aed, #a78bfa)' }
    ];
  }

  private extractList(response: any): any[] {
    if (Array.isArray(response)) return response;
    if (Array.isArray(response?.data)) return response.data;
    if (Array.isArray(response?.data?.items)) return response.data.items;
    if (Array.isArray(response?.items)) return response.items;
    if (Array.isArray(response?.value)) return response.value;
    return [];
  }

  private displayName(decoded: any): string {
    const name = [decoded?.firstName, decoded?.lastName].filter(Boolean).join(' ').trim();
    return name || decoded?.email || 'System Administrator';
  }
}
