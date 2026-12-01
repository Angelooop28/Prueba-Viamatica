import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { SharedModule } from '../../shared/shared.module';
import { GestorTurnsComponent } from './gestor-turns/gestor-turns.component';

const routes: Routes = [{ path: '', component: GestorTurnsComponent }];

@NgModule({
  declarations: [GestorTurnsComponent],
  imports: [SharedModule, RouterModule.forChild(routes)]
})
export class GestorTurnsModule {}
