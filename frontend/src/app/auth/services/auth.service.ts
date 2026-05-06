import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { ApiResult } from '../../core/models/api-response.model';

export interface LoginRequest { email: string; password: string; }
export interface AuthResponse {
  id: string; email: string; firstName: string; lastName: string;
  roles: string[]; token: { accessToken: string; refreshToken: string; };
}
export interface ForgotPasswordRequest { email: string; }

@Injectable({ providedIn: 'root' })
export class AuthService {
  private base = `${environment.apiUrl}/api/v1/Auth`;

  constructor(private http: HttpClient) {}

  login(body: LoginRequest): Observable<ApiResult<AuthResponse>> {
    return this.http.post<ApiResult<AuthResponse>>(`${this.base}/login`, body);
  }

  register(body: { firstName: string; lastName: string; email: string; password: string; phoneNumber?: string }): Observable<ApiResult<AuthResponse>> {
    return this.http.post<ApiResult<AuthResponse>>(`${this.base}/register`, body);
  }

  forgotPassword(body: ForgotPasswordRequest): Observable<ApiResult<unknown>> {
    return this.http.post<ApiResult<unknown>>(`${this.base}/forgot-password`, body);
  }

  resetPassword(body: { token: string; newPassword: string; confirmPassword: string }): Observable<ApiResult<unknown>> {
    return this.http.post<ApiResult<unknown>>(`${this.base}/reset-password`, body);
  }

  changePassword(body: { currentPassword: string; newPassword: string; confirmPassword: string }): Observable<ApiResult<unknown>> {
    return this.http.post<ApiResult<unknown>>(`${this.base}/change-password`, body);
  }

  logout(refreshToken: string): Observable<ApiResult<unknown>> {
    return this.http.post<ApiResult<unknown>>(`${this.base}/logout`, { refreshToken });
  }
}
