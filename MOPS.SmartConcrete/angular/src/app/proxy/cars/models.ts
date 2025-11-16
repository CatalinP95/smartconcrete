import type { AuditedEntityDto } from '@abp/ng.core';

export interface CarDto extends AuditedEntityDto<string> {
  licensePlate?: string;
  model?: string;
  year: number;
  vin?: string;
  isActive: boolean;
  km: number;
  insurance?: string;
  itp?: string;
  vignette?: string;
}

export interface CreateUpdateCarDto {
  licensePlate?: string;
  model?: string;
  year: number;
  vin?: string;
  isActive: boolean;
  km: number;
  insurance?: string;
  itp?: string;
  vignette?: string;
}
