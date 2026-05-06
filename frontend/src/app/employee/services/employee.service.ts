import { Injectable } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { ApiResult } from '../../core/models/api-response.model';
import { Employee, CreateEmployeeRequest, EmployeeSalarySummary } from '../models/employee.model';

export interface UserEmployeeSyncDetail {
  email: string;
  employeeCode?: string | null;
  status: string;
}

export interface UserEmployeeSyncResponse {
  synced: number;
  skipped: number;
  details: UserEmployeeSyncDetail[];
}

@Injectable({ providedIn: 'root' })
export class EmployeeService {
  private base = `${environment.apiUrl}/api/v1/employees`;

  constructor(private http: HttpClient) {}

  getAll(filters?: { department?: string; status?: string; search?: string; employmentType?: string; page?: number; pageSize?: number }): Observable<ApiResult<Employee[]>> {
    let params = new HttpParams();
    if (filters?.department)     params = params.set('department', filters.department);
    if (filters?.status)         params = params.set('status', filters.status);
    if (filters?.search)         params = params.set('search', filters.search);
    if (filters?.employmentType) params = params.set('employmentType', filters.employmentType);
    if (filters?.page)           params = params.set('page', filters.page);
    if (filters?.pageSize)       params = params.set('pageSize', filters.pageSize);
    return this.http.get<ApiResult<Employee[]>>(this.base, { params });
  }

  getById(id: string): Observable<ApiResult<Employee>> {
    return this.http.get<ApiResult<Employee>>(`${this.base}/${id}`);
  }

  getMe(): Observable<ApiResult<Employee>> {
    return this.http.get<ApiResult<Employee>>(`${this.base}/me`);
  }

  getSalarySummary(employeeId: string): Observable<EmployeeSalarySummary> {
    return this.http.get<EmployeeSalarySummary>(
      `${environment.apiUrl}/api/v1/payroll/employees/${encodeURIComponent(employeeId)}/salary-summary`
    );
  }

  create(body: CreateEmployeeRequest): Observable<ApiResult<{ id: string; employeeCode: string }>> {
    return this.http.post<ApiResult<{ id: string; employeeCode: string }>>(this.base, body);
  }

  update(id: string, body: Partial<CreateEmployeeRequest>): Observable<ApiResult<Employee>> {
    return this.http.put<ApiResult<Employee>>(`${this.base}/${id}`, { id, ...body });
  }

  updateMe(body: Partial<Employee>): Observable<ApiResult<Employee>> {
    return this.http.put<ApiResult<Employee>>(`${this.base}/me`, body);
  }

  updateStatus(id: string, status: string, lastWorkingDate?: string, terminationReason?: string): Observable<ApiResult<boolean>> {
    return this.http.patch<ApiResult<boolean>>(`${this.base}/${id}/status`, { id, status, lastWorkingDate, terminationReason });
  }

  delete(id: string): Observable<ApiResult<boolean>> {
    return this.http.delete<ApiResult<boolean>>(`${this.base}/${id}`);
  }

  syncUsersToEmployees(): Observable<UserEmployeeSyncResponse> {
    return this.http.post<UserEmployeeSyncResponse>(`${environment.apiUrl}/api/v1/admin/sync-users-to-employees`, {});
  }
}
