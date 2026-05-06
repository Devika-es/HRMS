import { NgModule } from '@angular/core';
import { SharedModule } from '../shared/shared.module';
import { EssRoutingModule } from './ess-routing.module';
import { EssProfileComponent } from './pages/profile/ess-profile.component';

@NgModule({
  declarations: [EssProfileComponent],
  imports: [SharedModule, EssRoutingModule]
})
export class EssModule {}
