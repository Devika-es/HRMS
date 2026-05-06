import { NgModule } from '@angular/core';
import { SharedModule } from '../shared/shared.module';
import { RecruitmentRoutingModule } from './recruitment-routing.module';
import { JobPostingsComponent } from './pages/job-postings/job-postings.component';
import { RequisitionsComponent } from './pages/requisitions/requisitions.component';
import { CandidatePipelineComponent } from './pages/candidate-pipeline/candidate-pipeline.component';

@NgModule({
  declarations: [JobPostingsComponent, RequisitionsComponent, CandidatePipelineComponent],
  imports: [SharedModule, RecruitmentRoutingModule]
})
export class RecruitmentModule {}
