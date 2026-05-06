import { Injectable, signal } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { ApiResult } from '../../core/models/api-response.model';

export interface LeaveRequest {
  id: string; employeeId: string; leaveType: string;
  startDate: string; endDate: string; reason: string;
  status: string; createdAt: string; createdBy?: string;
  employeeName?: string; employeeCode?: string; department?: string; employeeEmail?: string;
  workingDays?: number; approvedByName?: string; rejectionReason?: string;
  attachmentFileName?: string; attachmentUrl?: string;
  applicantRole?: string;  // Employee | Manager | PayrollAdmin | RecruitmentManager
}
export interface LeaveBalance {
  leaveType: string; totalDays: number; usedDays: number; remainingDays: number;
}
export interface ApplyLeaveRequest {
  employeeId: string; leaveType: string; startDate: string; endDate: string; reason: string;
  employeeEmail?: string; attachmentFileName?: string;
}

@Injectable({ providedIn: 'root' })
export class LeaveService {
  readonly pendingCount = signal(0);
  private base = `${environment.apiUrl}/api/v1/leave`;
  private legacyBase = `${environment.apiUrl}/api/v1/Leave`;
  private balanceBase = `${environment.apiUrl}/api/v1/leave/balances`;
  private legacyBalanceBase = `${environment.apiUrl}/api/v1/LeaveBalance`;

  constructor(private http: HttpClient) {}

  apply(body: ApplyLeaveRequest): Observable<ApiResult<string>> {
    return this.http.post<ApiResult<string>>(`${this.legacyBase}/apply`, body);
  }

  getAll(employeeId?: string): Observable<ApiResult<LeaveRequest[]>> {
    const params = employeeId ? `?employeeId=${employeeId}` : '';
    return this.http.get<ApiResult<LeaveRequest[]>>(`${this.legacyBase}${params}`);
  }

  approve(id: string): Observable<ApiResult<boolean>> {
    return this.http.patch<ApiResult<boolean>>(`${this.legacyBase}/requests/${id}/approve`, {});
  }

  reject(id: string, reason: string): Observable<ApiResult<boolean>> {
    return this.http.patch<ApiResult<boolean>>(
      `${this.legacyBase}/requests/${id}/reject`, { reason }
    );
  }

  cancel(id: string): Observable<ApiResult<boolean>> {
    return this.http.patch<ApiResult<boolean>>(
      `${this.legacyBase}/requests/${id}/cancel`, {}
    );
  }

  getBalances(employeeId: string): Observable<LeaveBalance[]> {
    return this.http.get<LeaveBalance[]>(`${this.legacyBalanceBase}/${employeeId}`);
  }

  getLeaveTypes(): Observable<string[]> {
    // Return the standard leave types — no dedicated backend endpoint needed
    return new Observable(observer => {
      observer.next(['Sick', 'Casual', 'Earned', 'Unpaid']);
      observer.complete();
    });
  }

  calculateDays(from: string, to: string): Observable<{ workingDays: number }> {
    // Calculate working days client-side (Mon–Fri, no holidays)
    return new Observable(observer => {
      const start = new Date(from);
      const end   = new Date(to);
      let days = 0;
      if (!isNaN(start.getTime()) && !isNaN(end.getTime()) && end >= start) {
        const cur = new Date(start);
        while (cur <= end) {
          const d = cur.getDay();
          if (d !== 0 && d !== 6) days++;
          cur.setDate(cur.getDate() + 1);
        }
      }
      observer.next({ workingDays: days });
      observer.complete();
    });
  }
}
