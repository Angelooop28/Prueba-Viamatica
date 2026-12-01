import { HttpClient, HttpContext, HttpParams } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import {
  AttentionTypeDto,
  BulkImportResult,
  CashDto,
  ClientDto,
  ContractDto,
  CreateUserRequest,
  DashboardMetrics,
  HireServiceRequest,
  MyCashDto,
  PagedResult,
  PaymentDto,
  PaymentMethodDto,
  SaveClientRequest,
  ServiceDto,
  TurnDto,
  UpdateUserRequest,
  UserDto,
  WelcomeDto
} from '../models/api.models';
import { SILENT_ERROR, withToast } from './auth.service';

@Injectable({ providedIn: 'root' })
export class IspApiService {
  constructor(private readonly http: HttpClient) {}

  getWelcome(): Observable<WelcomeDto> {
    return this.http.get<WelcomeDto>('/api/reports/welcome');
  }

  getDashboard(startDate: string, endDate: string): Observable<DashboardMetrics> {
    const params = new HttpParams().set('startDate', startDate).set('endDate', endDate);
    return this.http.get<DashboardMetrics>('/api/reports/dashboard', { params });
  }

  getUsers(paramsObj: { page: number; pageSize: number; search?: string; role?: string; statusId?: string }): Observable<PagedResult<UserDto>> {
    let params = new HttpParams()
      .set('page', paramsObj.page)
      .set('pageSize', paramsObj.pageSize);
    if (paramsObj.search) params = params.set('search', paramsObj.search);
    if (paramsObj.role) params = params.set('role', paramsObj.role);
    if (paramsObj.statusId) params = params.set('statusId', paramsObj.statusId);
    return this.http.get<PagedResult<UserDto>>('/api/users', { params });
  }

  getMyPendingUsers(): Observable<UserDto[]> {
    return this.http.get<UserDto[]>('/api/users/my-pending');
  }

  getActiveCashiers(): Observable<UserDto[]> {
    return this.http.get<UserDto[]>('/api/users/cashiers');
  }

  createUser(payload: CreateUserRequest, toastMsg = 'Usuario registrado correctamente.'): Observable<UserDto> {
    return this.http.post<UserDto>('/api/users', payload, { context: withToast(toastMsg) });
  }

  updateUser(id: number, payload: UpdateUserRequest): Observable<UserDto> {
    return this.http.put<UserDto>(`/api/users/${id}`, payload, {
      context: withToast('Usuario actualizado correctamente.')
    });
  }

  changeUserStatus(id: number, statusId: string): Observable<UserDto> {
    return this.http.patch<UserDto>(
      `/api/users/${id}/status`,
      { statusId },
      { context: withToast('Estado del usuario actualizado.') }
    );
  }

  approveUser(id: number): Observable<UserDto> {
    return this.http.post<UserDto>(
      `/api/users/${id}/approve`,
      {},
      { context: withToast('Usuario aprobado y habilitado.') }
    );
  }

  deleteUser(id: number): Observable<void> {
    return this.http.delete<void>(`/api/users/${id}`, {
      context: withToast('Usuario eliminado correctamente.')
    });
  }

  bulkImportUsers(file: File): Observable<BulkImportResult> {
    const form = new FormData();
    form.append('file', file);
    return this.http.post<BulkImportResult>('/api/users/bulk', form, {
      context: withToast('Archivo de usuarios procesado.')
    });
  }

  downloadUsersTemplate(): Observable<Blob> {
    return this.http.get('/api/users/bulk-template', { responseType: 'blob' });
  }

  getCashes(): Observable<CashDto[]> {
    return this.http.get<CashDto[]>('/api/cashes');
  }

  createCash(cashDescription: string, active = true): Observable<CashDto> {
    return this.http.post<CashDto>(
      '/api/cashes',
      { cashDescription, active },
      { context: withToast('Caja creada correctamente.') }
    );
  }

  assignCashier(cashId: number, userId: number): Observable<CashDto> {
    return this.http.post<CashDto>(
      `/api/cashes/${cashId}/cashiers`,
      { userId },
      { context: withToast('Cajero asignado a la caja.') }
    );
  }

  unassignCashier(cashId: number, userId: number): Observable<CashDto> {
    return this.http.delete<CashDto>(`/api/cashes/${cashId}/cashiers/${userId}`, {
      context: withToast('Cajero retirado de la caja.')
    });
  }

  getMyCashes(): Observable<MyCashDto[]> {
    return this.http.get<MyCashDto[]>('/api/cashes/my-cashes');
  }

  openCash(cashId: number): Observable<MyCashDto> {
    return this.http.post<MyCashDto>(
      `/api/cashes/${cashId}/open`,
      {},
      { context: withToast('Caja abierta. Puede iniciar operaciones.') }
    );
  }

  closeCash(cashId: number): Observable<MyCashDto> {
    return this.http.post<MyCashDto>(
      `/api/cashes/${cashId}/close`,
      {},
      { context: withToast('Caja cerrada y liberada.') }
    );
  }

  getAttentionTypes(): Observable<AttentionTypeDto[]> {
    return this.http.get<AttentionTypeDto[]>('/api/attention-types');
  }

  getTurns(paramsObj: {
    page: number;
    pageSize: number;
    date?: string;
    cashId?: number;
    statusId?: string;
  }): Observable<PagedResult<TurnDto>> {
    let params = new HttpParams()
      .set('page', paramsObj.page)
      .set('pageSize', paramsObj.pageSize);
    if (paramsObj.date) params = params.set('date', paramsObj.date);
    if (paramsObj.cashId) params = params.set('cashId', paramsObj.cashId);
    if (paramsObj.statusId) params = params.set('statusId', paramsObj.statusId);
    return this.http.get<PagedResult<TurnDto>>('/api/turns', { params });
  }

  createTurn(cashId: number, attentionTypeId: string): Observable<TurnDto> {
    return this.http.post<TurnDto>('/api/turns', { cashId, attentionTypeId });
  }

  getTurnQueue(): Observable<TurnDto[]> {
    return this.http.get<TurnDto[]>('/api/turns/queue');
  }

  startTurn(turnId: number): Observable<TurnDto> {
    return this.http.post<TurnDto>(
      `/api/turns/${turnId}/start`,
      {},
      { context: withToast('Turno tomado en atención.') }
    );
  }

  completeTurn(turnId: number, clientId: number | null, notes: string): Observable<TurnDto> {
    return this.http.post<TurnDto>(
      `/api/turns/${turnId}/complete`,
      { clientId, notes },
      { context: withToast('Turno finalizado como atendido.') }
    );
  }

  cancelTurn(turnId: number): Observable<TurnDto> {
    return this.http.post<TurnDto>(
      `/api/turns/${turnId}/cancel`,
      {},
      { context: withToast('Turno cancelado.') }
    );
  }

  getClients(paramsObj: { page: number; pageSize: number; search?: string; isActive?: boolean }): Observable<PagedResult<ClientDto>> {
    let params = new HttpParams()
      .set('page', paramsObj.page)
      .set('pageSize', paramsObj.pageSize);
    if (paramsObj.search) params = params.set('search', paramsObj.search);
    if (paramsObj.isActive !== undefined) params = params.set('isActive', paramsObj.isActive);
    return this.http.get<PagedResult<ClientDto>>('/api/clients', { params });
  }

  findClientByIdentification(identification: string, silent = false): Observable<ClientDto> {
    const context = silent ? new HttpContext().set(SILENT_ERROR, true) : undefined;
    return this.http.get<ClientDto>(`/api/clients/by-identification/${encodeURIComponent(identification)}`, { context });
  }

  createClient(payload: SaveClientRequest): Observable<ClientDto> {
    return this.http.post<ClientDto>('/api/clients', payload, {
      context: withToast('Cliente registrado correctamente.')
    });
  }

  updateClient(id: number, payload: SaveClientRequest): Observable<ClientDto> {
    return this.http.put<ClientDto>(`/api/clients/${id}`, payload, {
      context: withToast('Datos del cliente actualizados.')
    });
  }

  changeClientStatus(id: number, isActive: boolean): Observable<ClientDto> {
    return this.http.patch<ClientDto>(
      `/api/clients/${id}/status`,
      { isActive },
      { context: withToast('Estado del cliente actualizado.') }
    );
  }

  deleteClient(id: number): Observable<void> {
    return this.http.delete<void>(`/api/clients/${id}`, {
      context: withToast('Cliente eliminado.')
    });
  }

  bulkImportClients(file: File): Observable<BulkImportResult> {
    const form = new FormData();
    form.append('file', file);
    return this.http.post<BulkImportResult>('/api/clients/bulk', form, {
      context: withToast('Archivo de clientes procesado.')
    });
  }

  downloadClientsTemplate(): Observable<Blob> {
    return this.http.get('/api/clients/bulk-template', { responseType: 'blob' });
  }

  getServices(): Observable<ServiceDto[]> {
    return this.http.get<ServiceDto[]>('/api/services');
  }

  getPaymentMethods(): Observable<PaymentMethodDto[]> {
    return this.http.get<PaymentMethodDto[]>('/api/payment-methods');
  }

  getContracts(paramsObj: { page: number; pageSize: number; clientId?: number; identification?: string; statusId?: string }): Observable<PagedResult<ContractDto>> {
    let params = new HttpParams()
      .set('page', paramsObj.page)
      .set('pageSize', paramsObj.pageSize);
    if (paramsObj.clientId) params = params.set('clientId', paramsObj.clientId);
    if (paramsObj.identification) params = params.set('identification', paramsObj.identification);
    if (paramsObj.statusId) params = params.set('statusId', paramsObj.statusId);
    return this.http.get<PagedResult<ContractDto>>('/api/contracts', { params });
  }

  hireService(payload: HireServiceRequest): Observable<ContractDto> {
    return this.http.post<ContractDto>('/api/contracts', payload, {
      context: withToast('Contrato de internet activado en estado VIGENTE.')
    });
  }

  changeContractService(contractId: number, serviceId: number): Observable<ContractDto> {
    return this.http.post<ContractDto>(
      `/api/contracts/${contractId}/change-service`,
      { serviceId },
      { context: withToast('Cambio de plan aplicado (contrato anterior SUS, nuevo REN).') }
    );
  }

  changeContractPaymentMethod(contractId: number, methodPaymentId: number): Observable<ContractDto> {
    return this.http.patch<ContractDto>(
      `/api/contracts/${contractId}/payment-method`,
      { methodPaymentId },
      { context: withToast('Forma de pago del contrato actualizada.') }
    );
  }

  cancelContract(contractId: number): Observable<ContractDto> {
    return this.http.post<ContractDto>(
      `/api/contracts/${contractId}/cancel`,
      {},
      { context: withToast('Contrato cancelado.') }
    );
  }

  getPayments(paramsObj: { page: number; pageSize: number; clientId?: number; contractId?: number }): Observable<PagedResult<PaymentDto>> {
    let params = new HttpParams()
      .set('page', paramsObj.page)
      .set('pageSize', paramsObj.pageSize);
    if (paramsObj.clientId) params = params.set('clientId', paramsObj.clientId);
    if (paramsObj.contractId) params = params.set('contractId', paramsObj.contractId);
    return this.http.get<PagedResult<PaymentDto>>('/api/payments', { params });
  }

  registerPayment(contractId: number, amount: number): Observable<PaymentDto> {
    return this.http.post<PaymentDto>(
      '/api/payments',
      { contractId, amount },
      { context: withToast('Pago registrado correctamente.') }
    );
  }
}
