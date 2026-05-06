import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { map, Observable } from 'rxjs';
import { environment } from '../../../environments/environment';

export interface PayrollRun {
  runId: string; period: string; payGroup: string; status: string;
  totalGross: number; totalDeductions: number; totalNet: number;
  employeeCount: number; createdAt: string;
  details: PayrollDetail[];
  employees?: PayrollDetail[];
}

export interface PayrollDetail {
  employeeId: string;
  employeeCode?: string;
  employeeFullName?: string;
  employeeName?: string;
  grossSalary: number;
  totalDeductions: number;
  netPay: number;
  lopDays: number;
  pfEmployee: number;
  pfEmployer?: number;
  esiEmployee?: number;
  esiEmployer?: number;
  tds: number;
  payslipUrl?: string;
}

export interface SalaryComponent {
  id: string;
  name: string;
  code: string;
  type: string;
  calculationType: string;
  isStatutory: boolean;
  isActive: boolean;
}

export interface SalaryStructure {
  id: string;
  name: string;
  description: string;
  effectiveFrom: string;
}

export interface InitiatePayrollRequest { period: string; payGroup?: string; }

@Injectable({ providedIn: 'root' })
export class PayrollService {
  private base = `${environment.apiUrl}/api/v1/payroll`;

  constructor(private http: HttpClient) {}

  // ── Payroll Runs ──────────────────────────────────────────────────────────

  initiateRun(body: InitiatePayrollRequest): Observable<{ correlationId: string; payrollRunId: string; message: string }> {
    return this.http.post<any>(`${this.base}/runs`, body).pipe(map(r => ({
      correlationId: r.correlationId ?? r.CorrelationId ?? '',
      payrollRunId:  r.payrollRunId  ?? r.PayrollRunId  ?? '',
      message:       r.message       ?? r.Message       ?? ''
    })));
  }

  getRunDetails(id: string): Observable<any> {
    return this.http.get<any>(`${this.base}/runs/${id}/details`).pipe(
      map(r => {
        const raw = r?.data ?? r?.value ?? r;
        // If it's a status message (202 Accepted), return as-is
        if (raw?.message && !raw?.details && !raw?.employees) return raw;
        return this.normalizeRun(raw);
      })
    );
  }

  getRunsByPeriod(period: string): Observable<PayrollRun[]> {
    return this.http.get<any>(`${this.base}/runs?period=${encodeURIComponent(period)}`).pipe(
      map(r => {
        const list = r?.data ?? r?.value ?? r;
        const runs = Array.isArray(list) ? list : (list ? [list] : []);
        return runs.map((run: any) => this.normalizeRun(run));
      })
    );
  }

  approveHR(id: string): Observable<{ message: string }> {
    return this.http.patch<any>(`${this.base}/runs/${id}/approve-hr`, {}).pipe(
      map(r => ({ message: r?.message ?? r?.Message ?? 'HR approval submitted.' }))
    );
  }

  rejectHR(id: string, reason: string): Observable<{ message: string }> {
    return this.http.patch<any>(`${this.base}/runs/${id}/reject-hr`, { reason }).pipe(
      map(r => ({ message: r?.message ?? r?.Message ?? 'HR rejection submitted.' }))
    );
  }

  approveFinance(id: string): Observable<{ message: string }> {
    return this.http.patch<any>(`${this.base}/runs/${id}/approve-finance`, {}).pipe(
      map(r => ({ message: r?.message ?? r?.Message ?? 'Finance approval submitted.' }))
    );
  }

  rejectFinance(id: string, reason: string): Observable<{ message: string }> {
    return this.http.patch<any>(`${this.base}/runs/${id}/reject-finance`, { reason }).pipe(
      map(r => ({ message: r?.message ?? r?.Message ?? 'Finance rejection submitted.' }))
    );
  }

  // ── Salary Components ─────────────────────────────────────────────────────

  getComponents(): Observable<SalaryComponent[]> {
    return this.http.get<any>(`${this.base}/components`).pipe(
      map(r => {
        const list = r?.data ?? r?.value ?? r;
        return Array.isArray(list) ? list : [];
      })
    );
  }

  createComponent(body: {
    name: string; code: string; description: string;
    type: number; calculationType: number; formula?: string; isStatutory: boolean;
  }): Observable<string> {
    return this.http.post<any>(`${this.base}/components`, body).pipe(
      map(r => r?.data ?? r?.value ?? r ?? '')
    );
  }

  // ── Salary Structures ─────────────────────────────────────────────────────

  getStructures(): Observable<SalaryStructure[]> {
    return this.http.get<any>(`${this.base}/structures`).pipe(
      map(r => {
        const list = r?.data ?? r?.value ?? r;
        return Array.isArray(list) ? list : [];
      })
    );
  }

  createStructure(body: { name: string; description: string; gradeId: string; effectiveFrom: string }): Observable<string> {
    return this.http.post<any>(`${this.base}/structures`, body).pipe(
      map(r => r?.data ?? r?.value ?? r ?? '')
    );
  }

  // ── Salary Assignments ────────────────────────────────────────────────────

  assignSalary(employeeRef: string, body: {
    employeeId: string; structureId: string; ctc: number; effectiveFrom: string; revisionReason?: string;
  }): Observable<any> {
    return this.http.post<any>(`${this.base}/employees/${encodeURIComponent(employeeRef)}/assign`, body);
  }

  getSalarySummary(employeeRef: string): Observable<any> {
    return this.http.get<any>(`${this.base}/employees/${encodeURIComponent(employeeRef)}/salary-summary`);
  }

  // ── Helpers ───────────────────────────────────────────────────────────────

  normalizeRun(run: any): PayrollRun {
    if (!run) return run;
    return {
      runId:            run.runId            ?? run.RunId            ?? run.id ?? '',
      period:           run.period           ?? run.Period           ?? '',
      payGroup:         run.payGroup         ?? run.PayGroup         ?? '',
      status:           run.status           ?? run.Status           ?? '',
      totalGross:       run.totalGross       ?? run.TotalGross       ?? 0,
      totalDeductions:  run.totalDeductions  ?? run.TotalDeductions  ?? 0,
      totalNet:         run.totalNet         ?? run.TotalNet         ?? 0,
      employeeCount:    run.employeeCount    ?? run.EmployeeCount    ?? 0,
      createdAt:        run.createdAt        ?? run.CreatedAt        ?? '',
      details: (run.details ?? run.Details ?? run.employees ?? run.Employees ?? []).map((d: any) => ({
        employeeId:       d.employeeId       ?? d.EmployeeId       ?? '',
        employeeCode:     d.employeeCode     ?? d.EmployeeCode,
        employeeFullName: d.employeeFullName ?? d.EmployeeFullName,
        employeeName:     d.employeeName     ?? d.EmployeeName     ?? d.employeeFullName ?? d.EmployeeFullName,
        grossSalary:      d.grossSalary      ?? d.GrossSalary      ?? 0,
        totalDeductions:  d.totalDeductions  ?? d.TotalDeductions  ?? 0,
        netPay:           d.netPay           ?? d.NetPay           ?? 0,
        lopDays:          d.lopDays          ?? d.LopDays          ?? 0,
        pfEmployee:       d.pfEmployee       ?? d.PFEmployee       ?? 0,
        pfEmployer:       d.pfEmployer       ?? d.PFEmployer       ?? 0,
        esiEmployee:      d.esiEmployee      ?? d.ESIEmployee      ?? 0,
        esiEmployer:      d.esiEmployer      ?? d.ESIEmployer      ?? 0,
        tds:              d.tds              ?? d.TDS              ?? 0,
        payslipUrl:       d.payslipUrl       ?? d.PayslipUrl
      }))
    };
  }
}
