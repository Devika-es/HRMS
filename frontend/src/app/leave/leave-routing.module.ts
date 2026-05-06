import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { LeaveListComponent } from './pages/leave-list/leave-list.component';
import { LeaveApplyComponent } from './pages/leave-apply/leave-apply.component';
import { HiredEmployeeGuard } from '../core/guards/hired-employee.guard';

const routes: Routes = [
  { path: '', component: LeaveListComponent, canActivate: [HiredEmployeeGuard] },
  { path: 'apply', component: LeaveApplyComponent, canActivate: [HiredEmployeeGuard] }
];

@NgModule({
  imports: [RouterModule.forChild(routes)],
  exports: [RouterModule]
})
export class LeaveRoutingModule {}
