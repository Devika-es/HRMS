import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { ApiResult } from '../../core/models/api-response.model';

export interface AttendanceRecord {
  id: string;
  employeeId: string;
  date: string;
  punchInTime: string | null;
  punchOutTime: string | null;
  status: string;
  totalHoursWorked: number | null;
  remarks: string | null;
}

@Injectable({ providedIn: 'root' })
export class AttendanceService {
  private base = `${environment.apiUrl}/api/v1/Attendance`;

  constructor(private http: HttpClient) {}

  punchIn(): Observable<ApiResult<string>> {
    return this.http.post<ApiResult<string>>(`${this.base}/punch-in`, {});
  }

  punchOut(): Observable<ApiResult<string>> {
    return this.http.post<ApiResult<string>>(`${this.base}/punch-out`, {});
  }

  getMyAttendance(month: number, year: number): Observable<ApiResult<AttendanceRecord[]>> {
    return this.http.get<ApiResult<AttendanceRecord[]>>(
      `${this.base}/my?month=${month}&year=${year}`
    );
  }
}
