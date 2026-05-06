import { NgModule } from '@angular/core';
import { CandidateSharedModule } from './candidate-shared.module';
import { CandidateRoutingModule } from './candidate-routing.module';

@NgModule({
  imports: [CandidateSharedModule, CandidateRoutingModule]
})
export class CandidateModule {}
