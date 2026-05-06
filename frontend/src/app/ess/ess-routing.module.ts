import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { EssProfileComponent } from './pages/profile/ess-profile.component';

const routes: Routes = [
  { path: 'profile', component: EssProfileComponent }
];

@NgModule({
  imports: [RouterModule.forChild(routes)],
  exports: [RouterModule]
})
export class EssRoutingModule {}
