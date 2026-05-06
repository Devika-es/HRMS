import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { TokenService } from '../services/token.service';
import { MatSnackBar } from '@angular/material/snack-bar';

/**
 * Restricts /leave to Employee, Manager, and SystemAdmin only.
 * - Employee: applies for leave and views their own requests
 * - Manager / SystemAdmin: approves/rejects leave requests (Pending Approvals tab)
 * All other roles (PayrollAdmin, RecruitmentManager, Candidate) are redirected.
 */
export const employeeOnlyGuard: CanActivateFn = (_route, _state) => {
  const tokenService = inject(TokenService);
  const router       = inject(Router);
  const snackBar     = inject(MatSnackBar);

  const roles = tokenService.getRoles();

  if (roles.some(r => ['Employee', 'Manager', 'SystemAdmin'].includes(r))) return true;

  snackBar.open('Leave management is not available for your role.', 'Close', { duration: 3000 });
  return router.createUrlTree([tokenService.getDashboardRoute()]);
};
