import { Injectable } from '@angular/core';
import { CanActivate, Router } from '@angular/router';
import { TokenService } from '../services/token.service';

@Injectable({ providedIn: 'root' })
export class EmployeeDashboardGuard implements CanActivate {
  constructor(
    private tokenService: TokenService,
    private router: Router
  ) {}

  canActivate(): boolean {
    const role = this.tokenService.getPrimaryRole();
    if (role === 'Employee') return true;

    this.router.navigateByUrl(this.tokenService.getDashboardRoute(role));
    return false;
  }
}
