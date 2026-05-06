import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { PayrollRunComponent } from './pages/payroll-run/payroll-run.component';
import { SalaryStructureComponent } from './pages/salary-structure/salary-structure.component';

const routes: Routes = [
  { path: '', redirectTo: 'run', pathMatch: 'full' },
  { path: 'run', component: PayrollRunComponent },
  { path: 'salary', component: SalaryStructureComponent }
];

@NgModule({
  imports: [RouterModule.forChild(routes)],
  exports: [RouterModule]
})
export class PayrollRoutingModule {}
