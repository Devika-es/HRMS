import { NgModule } from '@angular/core';
import { SharedModule } from '../shared/shared.module';
import { CandidateDashboardComponent } from '../dashboard/pages/candidate-dashboard/candidate-dashboard.component';

@NgModule({
  declarations: [CandidateDashboardComponent],
  imports: [SharedModule],
  exports: [CandidateDashboardComponent]
})
export class CandidateSharedModule {}
