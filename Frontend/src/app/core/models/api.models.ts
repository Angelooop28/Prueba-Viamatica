export type UserRole = 'ADMIN' | 'GESTOR' | 'CAJERO';

export interface PagedResult<T> {
  items: T[];
  totalCount: number;
  page: number;
  pageSize: number;
  totalPages: number;
}

export interface BulkImportError {
  row: number;
  messages: string[];
}

export interface BulkImportResult {
  totalRows: number;
  imported: number;
  failed: number;
  errors: BulkImportError[];
}

export interface UserProfile {
  userId: number;
  username: string;
  email: string;
  identification: string;
  role: UserRole;
  statusId: string;
}

export interface LoginRequest {
  username: string;
  password: string;
}

export interface LoginResponse {
  token: string;
  expiresAt: string;
  user: UserProfile;
}

export interface RecoverPasswordRequest {
  username: string;
  identification: string;
  email: string;
  newPassword: string;
  confirmPassword: string;
}

export interface MenuItem {
  menuId: number;
  title: string;
  icon: string;
  route: string;
  orderIndex: number;
}

export interface UserDto {
  userId: number;
  username: string;
  email: string;
  identification: string;
  role: UserRole;
  statusId: string;
  statusDescription: string;
  failedAttempts: number;
  isSessionActive: boolean;
  creationDate: string;
  createdBy: string | null;
  approvedBy: string | null;
  dateApproval: string | null;
  cashes: string[];
}

export interface CreateUserRequest {
  username: string;
  email: string;
  identification: string;
  password: string;
  role: 'GESTOR' | 'CAJERO';
}

export interface UpdateUserRequest {
  email: string;
  identification: string;
  role: 'GESTOR' | 'CAJERO';
  password?: string;
}

export interface CashierRef {
  userId: number;
  username: string;
}

export interface CashDto {
  cashId: number;
  cashDescription: string;
  active: boolean;
  activeUserId: number | null;
  activeUsername: string | null;
  cashiers: CashierRef[];
}

export interface MyCashDto {
  cashId: number;
  cashDescription: string;
  active: boolean;
  isOpenByMe: boolean;
  isOpenByOther: boolean;
  activeUsername: string | null;
}

export interface AttentionTypeDto {
  attentionTypeId: string;
  description: string;
}

export interface TurnDto {
  turnId: number;
  description: string;
  turnDate: string;
  cashId: number;
  cashDescription: string;
  attentionTypeId: string;
  attentionTypeDescription: string;
  statusId: string;
  statusDescription: string;
  userGestorId: number;
  gestorUsername: string;
  attendedByUserId: number | null;
  attendedByUsername: string | null;
}

export interface ClientDto {
  clientId: number;
  name: string;
  lastname: string;
  identification: string;
  email: string;
  phoneNumber: string;
  address: string;
  referenceAddress: string;
  isActive: boolean;
  activeContracts: number;
}

export interface SaveClientRequest {
  name: string;
  lastname: string;
  identification: string;
  email: string;
  phoneNumber: string;
  address: string;
  referenceAddress: string;
}

export interface DeviceDto {
  deviceId: number;
  deviceName: string;
}

export interface ServiceDto {
  serviceId: number;
  serviceName: string;
  serviceDescription: string;
  speedMbps: number;
  price: number;
  devices: DeviceDto[];
}

export interface PaymentMethodDto {
  methodPaymentId: number;
  description: string;
}

export interface ContractDto {
  contractId: number;
  startDate: string;
  endDate: string;
  serviceId: number;
  serviceName: string;
  speedMbps: number;
  price: number;
  statusId: string;
  statusDescription: string;
  clientId: number;
  clientName: string;
  clientIdentification: string;
  methodPaymentId: number;
  paymentMethod: string;
  parentContractId: number | null;
  totalPaid: number;
}

export interface HireServiceRequest {
  client: SaveClientRequest;
  serviceId: number;
  methodPaymentId: number;
}

export interface PaymentDto {
  paymentId: number;
  paymentDate: string;
  amount: number;
  clientId: number;
  clientName: string;
  clientIdentification: string;
  contractId: number;
  serviceName: string;
}

export interface WelcomeDto {
  user: UserProfile;
  attendedToday: number;
  pendingToday: number;
  totalToday: number;
  pendingUsers: UserDto[];
}

export interface DashboardMetrics {
  users: {
    total: number;
    sessionActive: number;
    sessionInactive: number;
    active: number;
    inactive: number;
    blocked: number;
    pending: number;
    createdInRange: number;
  };
  totals: {
    turnsTotal: number;
    turnsAttended: number;
    contractsCreated: number;
    paymentsAmount: number;
  };
  usersByRole: Array<{ role: string; total: number }>;
  cashes: Array<{
    cashId: number;
    description: string;
    active: boolean;
    isOpen: boolean;
    activeUsername: string | null;
    assignedCashiers: number;
    turnsTotal: number;
    turnsAttended: number;
  }>;
  cashiers: Array<{
    userId: number;
    username: string;
    statusId: string;
    isSessionActive: boolean;
    cashes: string | null;
    turnsAttended: number;
  }>;
  gestores: Array<{
    userId: number;
    username: string;
    statusId: string;
    isSessionActive: boolean;
    turnsCreated: number;
    usersCreated: number;
  }>;
  turnsByDay: Array<{ date: string; total: number; attended: number }>;
  turnsByStatus: Array<{ status: string; total: number }>;
}

export interface ProblemDetailsResponse {
  title?: string;
  detail?: string;
  status?: number;
  errors?: Record<string, string[]>;
}
