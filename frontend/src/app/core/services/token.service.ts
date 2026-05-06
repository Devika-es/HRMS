import { Injectable } from '@angular/core';
import { jwtDecode } from 'jwt-decode';

interface JwtPayload {
  sub: string;
  email: string;
  firstName: string;
  lastName: string;
  'http://schemas.microsoft.com/ws/2008/06/identity/claims/role': string | string[];
  role?: string | string[];
  roles?: string | string[];
  exp: number;
}

@Injectable({ providedIn: 'root' })
export class TokenService {
  private readonly ACCESS_KEY = 'hrms_access_token';
  private readonly REFRESH_KEY = 'hrms_refresh_token';

  setTokens(accessToken: string, refreshToken: string): void {
    localStorage.setItem(this.ACCESS_KEY, accessToken);
    localStorage.setItem(this.REFRESH_KEY, refreshToken);
  }

  getAccessToken(): string | null {
    return localStorage.getItem(this.ACCESS_KEY);
  }

  getRefreshToken(): string | null {
    return localStorage.getItem(this.REFRESH_KEY);
  }

  clearTokens(): void {
    localStorage.removeItem(this.ACCESS_KEY);
    localStorage.removeItem(this.REFRESH_KEY);
  }

  isTokenValid(): boolean {
    const token = this.getAccessToken();
    if (!token) return false;
    try {
      const decoded = jwtDecode<JwtPayload>(token);
      return decoded.exp * 1000 > Date.now();
    } catch {
      return false;
    }
  }

  getDecodedToken(): JwtPayload | null {
    const token = this.getAccessToken();
    if (!token) return null;
    try {
      return jwtDecode<JwtPayload>(token);
    } catch {
      return null;
    }
  }

  getRoles(): string[] {
    const decoded = this.getDecodedToken();
    if (!decoded) return [];
    const roles = decoded['http://schemas.microsoft.com/ws/2008/06/identity/claims/role']
      ?? decoded.role
      ?? decoded.roles;
    const roleList = Array.isArray(roles) ? roles : roles ? [roles] : [];
    return roleList.map(role => this.normalizeRole(role)).filter(Boolean);
  }

  getPrimaryRole(): string {
    const roles = this.getRoles();
    const priority = [
      'SystemAdmin',
      'Manager',
      'PayrollAdmin',
      'RecruitmentManager',
      'Employee',
      'Candidate'
    ];
    return priority.find(role => roles.includes(role)) ?? '';
  }

  getDashboardRoute(role = this.getPrimaryRole()): string {
    const map: Record<string, string> = {
      SystemAdmin:         '/dashboard/admin',
      PayrollAdmin:        '/dashboard/payroll',
      Manager:             '/dashboard/manager',
      RecruitmentManager:  '/dashboard/recruitment',
      Employee:            '/dashboard/employee',
      Candidate:           '/candidate/dashboard'
    };
    return map[this.normalizeRole(role)] ?? '/auth/login';
  }

  getUserId(): string {
    return this.getDecodedToken()?.sub ?? '';
  }

  getEmail(): string {
    return this.getDecodedToken()?.email ?? '';
  }

  private normalizeRole(role: string): string {
    const normalized = (role ?? '').trim();
    const compact = normalized.replace(/[\s_-]/g, '').toUpperCase();

    const aliases: Record<string, string> = {
      SYSTEMADMIN:        'SystemAdmin',
      SYSTEMADMINISTRATOR:'SystemAdmin',
      ADMINISTRATOR:      'SystemAdmin',
      MANAGER:            'Manager',
      PAYROLLADMIN:       'PayrollAdmin',
      FINANCEMANAGER:     'PayrollAdmin',
      RECRUITMENTMANAGER: 'RecruitmentManager',
      EMPLOYEE:           'Employee',
      CANDIDATE:          'Candidate'
    };

    return aliases[compact] ?? normalized;
  }
}
