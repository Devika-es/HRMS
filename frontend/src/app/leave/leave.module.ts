import { NgModule } from '@angular/core';
import { SharedModule } from '../shared/shared.module';
import { LeaveRoutingModule } from './leave-routing.module';
import { LeaveApplyComponent } from './pages/leave-apply/leave-apply.component';
import { LeaveListComponent } from './pages/leave-list/leave-list.component';

@NgModule({
  declarations: [LeaveApplyComponent, LeaveListComponent],
  imports: [SharedModule, LeaveRoutingModule]
})
export class LeaveModule {}
