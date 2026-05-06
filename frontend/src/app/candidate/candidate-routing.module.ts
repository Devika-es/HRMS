import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { RoleGuard } from '../core/guards/role.guard';
import { CandidateDashboardComponent } from '../dashboard/pages/candidate-dashboard/candidate-dashboard.component';

const routes: Routes = [
  { path: 'dashboard', component: CandidateDashboardComponent, canActivate: [RoleGuard], data: { roles: ['Candidate'] } },
  { path: '', redirectTo: 'dashboard', pathMatch: 'full' }
];

@NgModule({
  imports: [RouterModule.forChild(routes)],
  exports: [RouterModule]
})
export class CandidateRoutingModule {}
