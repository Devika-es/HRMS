import { inject } from '@angular/core';
import { CanActivateFn, Router, ActivatedRouteSnapshot, RouterStateSnapshot } from '@angular/router';
import { TokenService } from '../services/token.service';
import { MatSnackBar } from '@angular/material/snack-bar';

const candidateAllowedPaths = ['/candidate/dashboard', '/jobs/open', '/recruitment/jobs', '/my-applications', '/profile'];

function isCandidateBlocked(tokenService: TokenService, url: string): boolean {
  const roles = tokenService.getRoles();
  if (!roles.includes('Candidate')) return false;
  if (roles.some(r => r !== 'Candidate')) return false;
  return !candidateAllowedPaths.some(path => url === path || url.startsWith(`${path}/`));
}

export const authGuard: CanActivateFn = (
  _route: ActivatedRouteSnapshot,
  state: RouterStateSnapshot
): boolean => {
  const tokenService = inject(TokenService);
  const router = inject(Router);
  const snackBar = inject(MatSnackBar);

  if (tokenService.isTokenValid()) {
    if (isCandidateBlocked(tokenService, state.url)) {
      snackBar.open('Access restricted. This area is for employees only.', 'Close', { duration: 3000 });
      router.navigate(['/candidate/dashboard']);
      return false;
    }
    return true;
  }

  // Store the attempted URL so we can redirect back after login
  router.navigate(['/auth/login'], { queryParams: { redirectUrl: state.url } });
  return false;
};

// Keep class-based guard for backward compatibility with existing NgModule usage
import { Injectable } from '@angular/core';
import { CanActivate } from '@angular/router';

@Injectable({ providedIn: 'root' })
export class AuthGuard implements CanActivate {
  constructor(
    private tokenService: TokenService,
    private router: Router,
    private snackBar: MatSnackBar
  ) {}

  canActivate(_route: ActivatedRouteSnapshot, state: RouterStateSnapshot): boolean {
    if (this.tokenService.isTokenValid()) {
      if (isCandidateBlocked(this.tokenService, state.url)) {
        this.snackBar.open('Access restricted. This area is for employees only.', 'Close', { duration: 3000 });
        this.router.navigate(['/candidate/dashboard']);
        return false;
      }
      return true;
    }
    this.router.navigate(['/auth/login'], { queryParams: { redirectUrl: state.url } });
    return false;
  }
}
