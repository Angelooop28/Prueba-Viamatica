import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { SharedModule } from '../../shared/shared.module';
import { AdminUsersComponent } from './admin-users/admin-users.component';

const routes: Routes = [{ path: '', component: AdminUsersComponent }];

@NgModule({
  declarations: [AdminUsersComponent],
  imports: [SharedModule, RouterModule.forChild(routes)]
})
export class AdminUsersModule {}
