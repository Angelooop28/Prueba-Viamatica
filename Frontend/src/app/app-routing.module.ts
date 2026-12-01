import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { authGuard, guestGuard, roleGuard } from './core/guards/auth.guards';
import { MainLayoutComponent } from './shared/components/main-layout/main-layout.component';

const routes: Routes = [
  {
    path: 'auth',
    canActivate: [guestGuard],
    loadChildren: () => import('./features/auth/auth.module').then((m) => m.AuthModule)
  },
  {
    path: '',
    component: MainLayoutComponent,
    canActivate: [authGuard],
    children: [
      {
        path: 'welcome',
        loadChildren: () => import('./features/welcome/welcome.module').then((m) => m.WelcomeModule)
      },
      {
        path: 'dashboard',
        canActivate: [roleGuard],
        data: { roles: ['ADMIN'] },
        loadChildren: () => import('./features/dashboard/dashboard.module').then((m) => m.DashboardModule)
      },
      {
        path: 'admin/users',
        canActivate: [roleGuard],
        data: { roles: ['ADMIN'] },
        loadChildren: () => import('./features/admin-users/admin-users.module').then((m) => m.AdminUsersModule)
      },
      {
        path: 'gestor/turns',
        canActivate: [roleGuard],
        data: { roles: ['GESTOR'] },
        loadChildren: () => import('./features/gestor-turns/gestor-turns.module').then((m) => m.GestorTurnsModule)
      },
      {
        path: 'cashier',
        canActivate: [roleGuard],
        data: { roles: ['CAJERO'] },
        loadChildren: () => import('./features/cashier/cashier.module').then((m) => m.CashierModule)
      },
      { path: '', pathMatch: 'full', redirectTo: 'welcome' }
    ]
  },
  { path: '**', redirectTo: 'welcome' }
];

@NgModule({
  imports: [RouterModule.forRoot(routes, { scrollPositionRestoration: 'top' })],
  exports: [RouterModule]
})
export class AppRoutingModule {}
