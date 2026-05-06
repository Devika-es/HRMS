import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { DashboardShellComponent } from './pages/dashboard-shell/dashboard-shell.component';
import { AdminDashboardComponent } from './pages/admin-dashboard/admin-dashboard.component';
import { PayrollDashboardComponent } from './pages/payroll-dashboard/payroll-dashboard.component';
import { RecruiterDashboardComponent } from './pages/recruiter-dashboard/recruiter-dashboard.component';
import { EmployeeDashboardComponent } from './pages/employee-dashboard/employee-dashboard.component';
import { CandidateDashboardComponent } from './pages/candidate-dashboard/candidate-dashboard.component';
import { ManagerDashboardComponent } from './pages/manager-dashboard/manager-dashboard.component';
import { RoleGuard } from '../core/guards/role.guard';
import { EmployeeDashboardGuard } from '../core/guards/employee-dashboard.guard';
import { EmployeeDetailComponent } from '../employee/pages/employee-detail/employee-detail.component';

const routes: Routes = [
  { path: '', component: DashboardShellComponent },
  { path: 'admin', component: AdminDashboardComponent, canActivate: [RoleGuard], data: { roles: ['SystemAdmin'] } },
  { path: 'manager', component: ManagerDashboardComponent, canActivate: [RoleGuard], data: { roles: ['Manager'] } },
  { path: 'payroll', component: PayrollDashboardComponent, canActivate: [RoleGuard], data: { roles: ['PayrollAdmin'] } },
  { path: 'recruitment', component: RecruiterDashboardComponent, canActivate: [RoleGuard], data: { roles: ['RecruitmentManager'] } },
  { path: 'recruiter', redirectTo: 'recruitment', pathMatch: 'full' },
  { path: 'employee/profile', component: EmployeeDetailComponent, canActivate: [RoleGuard], data: { roles: ['Employee'], self: true } },
  { path: 'employee', component: EmployeeDashboardComponent, canActivate: [EmployeeDashboardGuard] },
  { path: 'candidate', component: CandidateDashboardComponent, canActivate: [RoleGuard], data: { roles: ['Candidate'] } }
];

@NgModule({
  imports: [RouterModule.forChild(routes)],
  exports: [RouterModule]
})
export class DashboardRoutingModule {}
