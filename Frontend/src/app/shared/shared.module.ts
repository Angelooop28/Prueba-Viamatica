import { CommonModule } from '@angular/common';
import { NgModule } from '@angular/core';
import { FormsModule, ReactiveFormsModule } from '@angular/forms';
import { RouterModule } from '@angular/router';
import { MainLayoutComponent } from './components/main-layout/main-layout.component';
import { ModalComponent } from './components/modal/modal.component';
import { PaginationComponent } from './components/pagination/pagination.component';
import { SpinnerComponent } from './components/spinner/spinner.component';
import { ToastContainerComponent } from './components/toast-container/toast-container.component';
import { StatusBadgePipe, StatusLabelPipe } from './pipes/status.pipes';

@NgModule({
  declarations: [
    SpinnerComponent,
    ToastContainerComponent,
    ModalComponent,
    PaginationComponent,
    MainLayoutComponent,
    StatusLabelPipe,
    StatusBadgePipe
  ],
  imports: [CommonModule, RouterModule, FormsModule, ReactiveFormsModule],
  exports: [
    CommonModule,
    RouterModule,
    FormsModule,
    ReactiveFormsModule,
    SpinnerComponent,
    ToastContainerComponent,
    ModalComponent,
    PaginationComponent,
    MainLayoutComponent,
    StatusLabelPipe,
    StatusBadgePipe
  ]
})
export class SharedModule {}
