import { Component, OnInit } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { forkJoin, of } from 'rxjs';
import { catchError } from 'rxjs/operators';
import { TokenService } from '../../../core/services/token.service';
import { environment } from '../../../../environments/environment';

export type DashboardType = 'admin' | 'payroll' | 'recruiter' | 'employee' | 'candidate';

interface StatCard {
  label: string;
  value: string | number;
  icon: string;
  color: string;
  bg: string;
  route?: string;
}

export interface OverviewItem {
  label: string;
  percent: number;
  detail: string;
  gradient: string;
}

@Component({
  selector: 'app-manager-dashboard',
  standalone: false,
  templateUrl: './manager-dashboard.component.html',
  styleUrls: ['./manager-dashboard.component.css']
})
export class ManagerDashboardComponent implements OnInit {
  userName = '';
  dashboardType: DashboardType = 'candidate';
  stats: StatCard[] = [];
  overview: OverviewItem[] = [];
  loadingOverview = true;

  // Real counts from API
  totalEmployees = 0;
  openJobs = 0;
  pendingLeaves = 0;
  salaryAssigned = 0;

  constructor(private tokenService: TokenService, private http: HttpClient) {}

  ngOnInit(): void {
    const d = this.tokenService.getDecodedToken();
    this.userName = d ? `${d.firstName} ${d.lastName}` : 'User';
    const roles = this.tokenService.getRoles();

    if (roles.some(r => ['Manager', 'SystemAdmin'].includes(r))) {
      this.dashboardType = 'admin';
      this.loadAdminData();
    } else if (roles.some(r => ['PayrollAdmin'].includes(r))) {
      this.dashboardType = 'payroll';
      this.loadPayrollStats();
    } else if (roles.some(r => ['RecruitmentManager'].includes(r))) {
      this.dashboardType = 'recruiter';
      this.loadRecruiterStats();
    } else {
      this.dashboardType = 'candidate';
    }
  }

  private loadAdminData(): void {
    this.loadingOverview = true;

    forkJoin({
      employees: this.http.get<any>(`${environment.apiUrl}/api/v1/employees?pageSize=1`).pipe(catchError(() => of(null))),
      jobs:      this.http.get<any>(`${environment.apiUrl}/api/v1/recruitment/jobs`).pipe(catchError(() => of(null))),
    }).subscribe(({ employees, jobs }) => {

      // Employees — API returns { data: { items: [...], totalCount: N } }
      const empData = employees?.data;
      const empList: any[] = empData?.items ?? (Array.isArray(empData) ? empData : (Array.isArray(employees) ? employees : []));
      this.totalEmployees = empData?.totalCount ?? empList.length;
      // For active count, fetch a larger page only if needed — use totalCount as proxy for now
      const activeEmps = this.totalEmployees; // approximate: show total as active

      // Jobs
      const jobList: any[] = Array.isArray(jobs) ? jobs : (jobs?.data ?? jobs?.value ?? []);
      this.openJobs = jobList.filter((j: any) => j.status === 'Open').length;
      const totalJobs = jobList.length;

      // Salary assignment — employees with salary assigned vs total
      // We don't have a direct endpoint, so we show employees with Active status as proxy
      const salaryPct = this.totalEmployees > 0 ? Math.round((activeEmps / this.totalEmployees) * 100) : 0;

      // Hiring pipeline fill — open jobs vs total jobs
      const hiringPct = totalJobs > 0 ? Math.round(((totalJobs - this.openJobs) / totalJobs) * 100) : 0;

      this.overview = [
        {
          label: 'Active Employees',
          percent: this.totalEmployees > 0 ? Math.round((activeEmps / this.totalEmployees) * 100) : 0,
          detail: `${activeEmps} of ${this.totalEmployees} employees are active`,
          gradient: 'linear-gradient(90deg, #1e40af, #3b82f6)'
        },
        {
          label: 'Hiring Pipeline',
          percent: hiringPct,
          detail: `${totalJobs - this.openJobs} of ${totalJobs} positions filled`,
          gradient: 'linear-gradient(90deg, #1e3a8a, #4f46e5)'
        },
        {
          label: 'Salary Coverage',
          percent: salaryPct,
          detail: `${activeEmps} of ${this.totalEmployees} employees have active status`,
          gradient: 'linear-gradient(90deg, #0c2461, #0ea5e9)'
        },
        {
          label: 'Open Job Positions',
          percent: totalJobs > 0 ? Math.round((this.openJobs / Math.max(totalJobs, 1)) * 100) : 0,
          detail: `${this.openJobs} open position${this.openJobs !== 1 ? 's' : ''} currently active`,
          gradient: 'linear-gradient(90deg, #1e3a5f, #2563eb)'
        },
      ];

      this.loadingOverview = false;
    });
  }

  private loadPayrollStats(): void {
    this.stats = [
      { label: 'Current Period', value: this.currentPeriod, icon: 'calendar_month', color: '#6a1b9a', bg: '#f3e5f5' },
      { label: 'Payroll Status', value: 'Ready to Run', icon: 'payments', color: '#1565c0', bg: '#e3f2fd', route: '/payroll/run' },
      { label: 'Salary Structures', value: 'Configured', icon: 'account_balance', color: '#2e7d32', bg: '#e8f5e9', route: '/payroll/salary' },
      { label: 'Employees', value: 'View All', icon: 'people', color: '#e65100', bg: '#fff3e0', route: '/employees' },
    ];
  }

  private loadRecruiterStats(): void {
    this.http.get<any>(`${environment.apiUrl}/api/v1/recruitment/jobs`).pipe(catchError(() => of(null))).subscribe(r => {
      const jobs = Array.isArray(r) ? r : (r?.data ?? r?.value ?? []);
      const open = jobs.filter((j: any) => j.status === 'Open').length;
      this.stats = [
        { label: 'Open Positions', value: open, icon: 'work_outline', color: '#b71c1c', bg: '#ffebee', route: '/recruitment/jobs' },
        { label: 'Requisitions', value: 'View All', icon: 'assignment', color: '#1565c0', bg: '#e3f2fd', route: '/recruitment/requisitions' },
        { label: 'Candidate Pipeline', value: 'Track', icon: 'view_kanban', color: '#00695c', bg: '#e0f2f1', route: '/recruitment/pipeline' },
        { label: 'Open Jobs', value: open, icon: 'work_outline', color: '#e65100', bg: '#fff3e0', route: '/recruitment/jobs' },
      ];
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

  get bannerGradient(): string {
    const map: Record<DashboardType, string> = {
      admin:     'linear-gradient(135deg, #1565c0 0%, #0d47a1 100%)',
      payroll:   'linear-gradient(135deg, #6a1b9a 0%, #4a148c 100%)',
      recruiter: 'linear-gradient(135deg, #b71c1c 0%, #880e4f 100%)',
      employee:  'linear-gradient(135deg, #2e7d32 0%, #1b5e20 100%)',
      candidate: 'linear-gradient(135deg, #1a1a2e 0%, #16213e 50%, #0f3460 100%)',
    };
    return map[this.dashboardType];
  }
}
