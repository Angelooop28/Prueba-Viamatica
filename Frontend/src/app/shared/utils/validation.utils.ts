import { Validators } from '@angular/forms';

export const ISP_PATTERNS = {
  username: /^(?=.*[A-Za-z])(?=.*\d)[A-Za-z\d]{8,20}$/,
  password: /^(?=.*[A-Z])(?=.*\d).{8,30}$/,
  identification: /^\d{10,13}$/,
  phone: /^09\d{8,13}$/,
  personName: /^[A-Za-zÁÉÍÓÚáéíóúÑñÜü ]+$/
};

export const ISP_VALIDATORS = {
  username: [Validators.required, Validators.minLength(8), Validators.maxLength(20), Validators.pattern(ISP_PATTERNS.username)],
  password: [Validators.required, Validators.minLength(8), Validators.maxLength(30), Validators.pattern(ISP_PATTERNS.password)],
  identification: [Validators.required, Validators.pattern(ISP_PATTERNS.identification)],
  email: [Validators.required, Validators.email, Validators.maxLength(150)],
  phone: [Validators.required, Validators.pattern(ISP_PATTERNS.phone)],
  address: [Validators.required, Validators.minLength(20), Validators.maxLength(100)],
  personName: [Validators.required, Validators.minLength(2), Validators.maxLength(100), Validators.pattern(ISP_PATTERNS.personName)]
};

export function triggerBlobDownload(blob: Blob, filename: string): void {
  const url = URL.createObjectURL(blob);
  const anchor = document.createElement('a');
  anchor.href = url;
  anchor.download = filename;
  anchor.click();
  URL.revokeObjectURL(url);
}
