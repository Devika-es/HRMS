import { Component, OnInit } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { catchError, of } from 'rxjs';
import { TokenService } from '../../../core/services/token.service';
import { environment } from '../../../../environments/environment';

@Component({
  selector: 'app-payroll-dashboard',
  standalone: false,
  templateUrl: './payroll-dashboard.component.html',
  styleUrls: ['./payroll-dashboard.component.css']
})
export class PayrollDashboardComponent implements OnInit {
  userName = '';
  loading = true;
  totalRuns = 0;
  disbursedRuns = 0;
  pendingRuns = 0;
  recentActivity: { icon: string; label: string; time: string; color: string }[] = [];

  constructor(private tokenService: TokenService, private http: HttpClient) {}

  ngOnInit(): void {
    const d = this.tokenService.getDecodedToken();
    this.userName = d ? `${d.firstName} ${d.lastName}` : 'User';
    this.loadPayrollData();
  }

  private loadPayrollData(): void {
    this.loading = true;
    this.http.get<any>(`${environment.apiUrl}/api/v1/payroll/runs`)
      .pipe(catchError(() => of(null)))
      .subscribe(res => {
        const runs: any[] = Array.isArray(res) ? res
          : Array.isArray(res?.data?.items) ? res.data.items
          : Array.isArray(res?.data) ? res.data
          : Array.isArray(res?.value) ? res.value : [];

        this.totalRuns = runs.length;
        this.disbursedRuns = runs.filter((r: any) => r.status === 'Disbursed' || r.status === 4).length;
        this.pendingRuns   = runs.filter((r: any) => ['Draft','Computed','Approved'].includes(r.status) || [0,1,2].includes(r.status)).length;

        this.recentActivity = runs.slice(0, 4).map((r: any) => ({
          icon:  r.status === 'Disbursed' || r.status === 4 ? 'check_circle' : 'pending',
          label: `Payroll run — ${r.period ?? r.payGroup ?? 'N/A'}`,
          time:  r.createdAt ? new Date(r.createdAt).toLocaleDateString('en-IN', { day: 'numeric', month: 'short', year: 'numeric' }) : '',
          color: r.status === 'Disbursed' || r.status === 4 ? '#2e7d32' : '#1565c0'
        }));

        if (this.recentActivity.length === 0) {
          this.recentActivity = [{ icon: 'info', label: 'No payroll runs yet. Start your first run.', time: '', color: '#64748b' }];
        }

        this.loading = false;
      });
  }

  get greeting(): string {
    const h = new Date().getHours();
    if (h < 12) return 'Good morning';
    if (h < 17) return 'Good afternoon';
    return 'Good evening';
  }

  get currentPeriod(): string {
    const now = new Date();
    return `${String(now.getMonth() + 1).padStart(2, '0')}-${now.getFullYear()}`;
  }
}
