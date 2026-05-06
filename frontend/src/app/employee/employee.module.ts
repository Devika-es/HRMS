import { NgModule } from '@angular/core';
import { SharedModule } from '../shared/shared.module';
import { EmployeeRoutingModule } from './employee-routing.module';
import { EmployeeListComponent } from './pages/employee-list/employee-list.component';
import { EmployeeCreateComponent } from './pages/employee-create/employee-create.component';

@NgModule({
  declarations: [EmployeeListComponent, EmployeeCreateComponent],
  imports: [SharedModule, EmployeeRoutingModule]
})
export class EmployeeModule {}
