import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { AuthGuard } from './core/guards/auth.guard';
import { hiredEmployeeGuard } from './core/guards/hired-employee.guard';
import { employeeOnlyGuard } from './core/guards/employee-only.guard';
import { RoleRedirectGuard } from './core/guards/role-redirect.guard';
import { RoleGuard } from './core/guards/role.guard';

const routes: Routes = [
  {
    path: '',
    pathMatch: 'full',
    canActivate: [RoleRedirectGuard],
    children: []
  },
  {
    path: 'auth',
    loadChildren: () => import('./auth/auth.module').then(m => m.AuthModule)
  },
  {
    path: 'dashboard',
    canActivate: [AuthGuard],
    loadChildren: () => import('./dashboard/dashboard.module').then(m => m.DashboardModule)
  },
  {
    path: 'setup-profile',
    loadComponent: () => import('./auth/pages/setup-profile/setup-profile.component').then(m => m.SetupProfileComponent)
  },
  { path: 'jobs/open',        redirectTo: 'recruitment/jobs',    pathMatch: 'full' },
  { path: 'my-applications',  redirectTo: 'candidate/dashboard', pathMatch: 'full' },
  {
    path: 'candidate',
    canActivate: [AuthGuard],
    loadChildren: () => import('./candidate/candidate.module').then(m => m.CandidateModule)
  },
  {
    path: 'employees',
    canActivate: [AuthGuard, hiredEmployeeGuard],
    loadChildren: () => import('./employee/employee.module').then(m => m.EmployeeModule)
  },
  {
    path: 'leave',
    canActivate: [AuthGuard, employeeOnlyGuard],
    loadChildren: () => import('./leave/leave.module').then(m => m.LeaveModule)
  },
  {
    path: 'attendance',
    canActivate: [AuthGuard, hiredEmployeeGuard],
    loadChildren: () => import('./attendance/attendance.module').then(m => m.AttendanceModule)
  },
  {
    path: 'payroll',
    canActivate: [AuthGuard, hiredEmployeeGuard],
    loadChildren: () => import('./payroll/payroll.module').then(m => m.PayrollModule)
  },
  {
    path: 'recruitment',
    canActivate: [AuthGuard],
    loadChildren: () => import('./recruitment/recruitment.module').then(m => m.RecruitmentModule)
  },
  {
    path: 'ess',
    canActivate: [AuthGuard, hiredEmployeeGuard],
    loadChildren: () => import('./ess/ess.module').then(m => m.EssModule)
  },

  {
    path: '**',
    canActivate: [RoleRedirectGuard],
    children: []
  }
];

@NgModule({
  imports: [RouterModule.forRoot(routes)],
  exports: [RouterModule]
})
export class AppRoutingModule {}
