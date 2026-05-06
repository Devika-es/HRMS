import { NgModule } from '@angular/core';
import { SharedModule } from '../shared/shared.module';
import { AttendanceRoutingModule } from './attendance-routing.module';
import { ClockInOutComponent } from './pages/clock-in-out/clock-in-out.component';

@NgModule({
  declarations: [ClockInOutComponent],
  imports: [SharedModule, AttendanceRoutingModule]
})
export class AttendanceModule {}
