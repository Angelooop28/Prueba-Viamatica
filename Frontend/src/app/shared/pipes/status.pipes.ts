import { Pipe, PipeTransform } from '@angular/core';

@Pipe({ name: 'statusLabel' })
export class StatusLabelPipe implements PipeTransform {
  private readonly labels: Record<string, string> = {
    ACT: 'Activo',
    INA: 'Inactivo',
    PEN: 'Pendiente',
    BLO: 'Bloqueado',
    VIG: 'Vigente',
    SUS: 'Sustituido',
    REN: 'Renovación',
    CAN: 'Cancelado',
    EAT: 'En atención',
    ATE: 'Atendido'
  };

  transform(code: string | null | undefined): string {
    if (!code) return '';
    return this.labels[code] ?? code;
  }
}

@Pipe({ name: 'statusBadge' })
export class StatusBadgePipe implements PipeTransform {
  transform(code: string | null | undefined): string {
    switch (code) {
      case 'ACT':
      case 'VIG':
      case 'ATE':
        return 'isp-badge-green';
      case 'PEN':
      case 'SUS':
        return 'isp-badge-amber';
      case 'EAT':
      case 'REN':
        return 'isp-badge-blue';
      case 'BLO':
      case 'CAN':
        return 'isp-badge-red';
      default:
        return 'isp-badge-slate';
    }
  }
}
