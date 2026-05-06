import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { ClockInOutComponent } from './pages/clock-in-out/clock-in-out.component';
import { HiredEmployeeGuard } from '../core/guards/hired-employee.guard';

const routes: Routes = [
  { path: '', component: ClockInOutComponent, canActivate: [HiredEmployeeGuard] }
];

@NgModule({
  imports: [RouterModule.forChild(routes)],
  exports: [RouterModule]
})
export class AttendanceRoutingModule {}
