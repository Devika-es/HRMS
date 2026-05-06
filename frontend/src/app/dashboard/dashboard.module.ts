import { NgModule } from '@angular/core';
import { SharedModule } from '../shared/shared.module';
import { DashboardRoutingModule } from './dashboard-routing.module';

import { DashboardShellComponent } from './pages/dashboard-shell/dashboard-shell.component';
import { AdminDashboardComponent } from './pages/admin-dashboard/admin-dashboard.component';
import { PayrollDashboardComponent } from './pages/payroll-dashboard/payroll-dashboard.component';
import { RecruiterDashboardComponent } from './pages/recruiter-dashboard/recruiter-dashboard.component';
import { EmployeeDashboardComponent } from './pages/employee-dashboard/employee-dashboard.component';
import { ManagerDashboardComponent } from './pages/manager-dashboard/manager-dashboard.component';
import { CandidateSharedModule } from '../candidate/candidate-shared.module';

@NgModule({
  declarations: [
    DashboardShellComponent,
    AdminDashboardComponent,
    PayrollDashboardComponent,
    RecruiterDashboardComponent,
    EmployeeDashboardComponent,
    ManagerDashboardComponent
  ],
  imports: [SharedModule, CandidateSharedModule, DashboardRoutingModule]
})
export class DashboardModule {}
