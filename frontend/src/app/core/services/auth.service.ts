import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { BehaviorSubject, Observable, tap } from 'rxjs';
import { jwtDecode } from 'jwt-decode';
import { environment } from '../../../environments/environment';
import { LoginRequest, AuthResponse, ApiResult, JwtPayload } from '../../shared/models/auth.models';
import { TokenService } from './token.service';

@Injectable({
  providedIn: 'root'
})
export class AuthService {
  private currentUserSubject = new BehaviorSubject<AuthResponse | null>(null);
  public currentUser$ = this.currentUserSubject.asObservable();

  constructor(
    private http: HttpClient,
    private tokenService: TokenService
  ) {
    this.loadUserFromStorage();
  }

  login(credentials: LoginRequest): Observable<ApiResult<AuthResponse>> {
    return this.http.post<ApiResult<AuthResponse>>(
      `${environment.apiUrl}/api/v1/Auth/login`,
      credentials
    ).pipe(
      tap(result => {
        if (result.success && result.data) {
          this.setUser(result.data);
        }
      })
    );
  }

  logout(): void {
    localStorage.removeItem('access_token');
    localStorage.removeItem('refresh_token');
    localStorage.removeItem('user');
    this.currentUserSubject.next(null);
  }

  getToken(): string | null {
    return this.tokenService.getAccessToken();
  }

  isAuthenticated(): boolean {
    const token = this.getToken();
    if (!token) return false;
    
    try {
      const decoded = jwtDecode<JwtPayload>(token);
      return decoded.exp * 1000 > Date.now();
    } catch {
      return false;
    }
  }

  getUserRoles(): string[] {
    return this.tokenService.getRoles();
  }

  hasRole(role: string): boolean {
    return this.getUserRoles().includes(role);
  }

  getUserRole(): string {
    return this.tokenService.getPrimaryRole();
  }

  getDashboardRoute(role = this.getUserRole()): string {
    return this.tokenService.getDashboardRoute(role);
  }

  private setUser(user: AuthResponse): void {
    localStorage.setItem('access_token', user.token.accessToken);
    localStorage.setItem('refresh_token', user.token.refreshToken);
    localStorage.setItem('user', JSON.stringify(user));
    this.currentUserSubject.next(user);
  }

  private loadUserFromStorage(): void {
    const userJson = localStorage.getItem('user');
    if (userJson && this.isAuthenticated()) {
      this.currentUserSubject.next(JSON.parse(userJson));
    }
  }
}
