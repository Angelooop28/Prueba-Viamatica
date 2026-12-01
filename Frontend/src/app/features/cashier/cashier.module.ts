import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { SharedModule } from '../../shared/shared.module';
import { ClientsComponent } from './clients/clients.component';
import { OperationsComponent } from './operations/operations.component';

const routes: Routes = [
  { path: 'operations', component: OperationsComponent },
  { path: 'clients', component: ClientsComponent },
  { path: '', pathMatch: 'full', redirectTo: 'operations' }
];

@NgModule({
  declarations: [OperationsComponent, ClientsComponent],
  imports: [SharedModule, RouterModule.forChild(routes)]
})
export class CashierModule {}
