import { Injectable } from '@angular/core';
import { CanActivate, Router, UrlTree } from '@angular/router';
import { TokenService } from '../services/token.service';

@Injectable({ providedIn: 'root' })
export class RoleRedirectGuard implements CanActivate {
  constructor(
    private tokenService: TokenService,
    private router: Router
  ) {}

  canActivate(): UrlTree {
    if (!this.tokenService.isTokenValid()) {
      return this.router.createUrlTree(['/auth/login']);
    }

    return this.router.parseUrl(this.tokenService.getDashboardRoute());
  }
}
