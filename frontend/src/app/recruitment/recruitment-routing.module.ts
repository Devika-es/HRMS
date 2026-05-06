import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { JobPostingsComponent } from './pages/job-postings/job-postings.component';
import { RequisitionsComponent } from './pages/requisitions/requisitions.component';
import { CandidatePipelineComponent } from './pages/candidate-pipeline/candidate-pipeline.component';
import { RoleGuard } from '../core/guards/role.guard';

const recruitmentRoles = ['RecruitmentManager', 'Manager', 'SystemAdmin'];
const requisitionRoles = recruitmentRoles;

const routes: Routes = [
  { path: '', redirectTo: 'requisitions', pathMatch: 'full' },
  { path: 'requisitions', component: RequisitionsComponent, canActivate: [RoleGuard], data: { roles: requisitionRoles } },
  { path: 'jobs', component: JobPostingsComponent },
  { path: 'pipeline', component: CandidatePipelineComponent, canActivate: [RoleGuard], data: { roles: recruitmentRoles } }
];

@NgModule({
  imports: [RouterModule.forChild(routes)],
  exports: [RouterModule]
})
export class RecruitmentRoutingModule {}
