import { Injectable } from '@angular/core';
import { CanActivate, ActivatedRouteSnapshot, Router } from '@angular/router';
import { TokenService } from '../services/token.service';

@Injectable({ providedIn: 'root' })
export class RoleGuard implements CanActivate {
  constructor(private tokenService: TokenService, private router: Router) {}

  canActivate(route: ActivatedRouteSnapshot): boolean {
    const requiredRoles: string[] = route.data['roles'] ?? [];
    const userRoles = this.tokenService.getRoles();
    const hasRole = requiredRoles.some(r => userRoles.includes(r));
    if (!hasRole) {
      this.router.navigateByUrl(this.tokenService.getDashboardRoute());
      return false;
    }
    return true;
  }
}
