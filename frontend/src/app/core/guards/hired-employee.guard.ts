import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { TokenService } from '../services/token.service';
import { CurrentEmployeeService } from '../services/current-employee.service';
import { MatSnackBar } from '@angular/material/snack-bar';

const ELEVATED_ROLES = [
  'SystemAdmin', 'Manager', 'PayrollAdmin', 'RecruitmentManager'
];

const CANDIDATE_ALLOWED_ROUTES = [
  '/candidate/dashboard', '/candidate', '/recruitment/jobs'
];

/**
 * Functional guard (Angular 21) — no class, no injection context issues.
 *
 * - Elevated roles (HR, Admin, etc.): always allowed
 * - Employee role: allowed (they are hired employees)
 * - Candidate role: blocked — redirect to /dashboard with toast
 * - No role / unknown: redirect to /dashboard
 */
export const hiredEmployeeGuard: CanActivateFn = (route, state) => {
  const tokenService = inject(TokenService);
  const router       = inject(Router);
  const snackBar     = inject(MatSnackBar);

  const roles = tokenService.getRoles();

  // Elevated HR/Admin roles always pass
  if (roles.some(r => ELEVATED_ROLES.includes(r))) return true;

  // Hired employees pass
  if (roles.includes('Employee')) return true;

  // Candidates are blocked from HR/payroll/employee routes
  if (roles.includes('Candidate')) {
    const url = state.url;
    const isAllowed = CANDIDATE_ALLOWED_ROUTES.some(r => url.startsWith(r));
    if (!isAllowed) {
      snackBar.open('Access restricted. This area is for employees only.', 'Close', { duration: 4000 });
      return router.createUrlTree(['/candidate/dashboard']);
    }
    return true;
  }

  // Unknown role — send to dashboard
  return router.createUrlTree(['/dashboard']);
};

// Keep class-based guard for backward compatibility with existing route config
import { Injectable } from '@angular/core';
import { CanActivate, ActivatedRouteSnapshot, RouterStateSnapshot } from '@angular/router';

@Injectable({ providedIn: 'root' })
export class HiredEmployeeGuard implements CanActivate {
  constructor(
    private tokenService: TokenService,
    private currentEmployee: CurrentEmployeeService,
    private router: Router
  ) {}

  canActivate(_route: ActivatedRouteSnapshot, state: RouterStateSnapshot): boolean {
    const roles = this.tokenService.getRoles();

    if (roles.some(r => ELEVATED_ROLES.includes(r))) return true;
    if (roles.includes('Employee')) return true;

    if (roles.includes('Candidate')) {
      const isAllowed = CANDIDATE_ALLOWED_ROUTES.some(r => state.url.startsWith(r));
      if (!isAllowed) {
        this.router.navigate(['/candidate/dashboard']);
        return false;
      }
      return true;
    }

    this.router.navigate(['/dashboard']);
    return false;
  }
}
