import { NgModule } from '@angular/core';
import { SharedModule } from '../shared/shared.module';
import { PayrollRoutingModule } from './payroll-routing.module';
import { PayrollDetailDialogComponent, PayrollRunComponent } from './pages/payroll-run/payroll-run.component';
import { SalaryStructureComponent } from './pages/salary-structure/salary-structure.component';

@NgModule({
  declarations: [PayrollRunComponent, PayrollDetailDialogComponent, SalaryStructureComponent],
  imports: [SharedModule, PayrollRoutingModule]
})
export class PayrollModule {}
