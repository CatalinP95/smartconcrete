import type { CreateOrEditMeasuringUnitDto, GetMeasuringUnitForEditOutput, GetMeasuringUnitForViewDto } from './dtos/models';
import { RestService, Rest } from '@abp/ng.core';
import type { PagedResultDto } from '@abp/ng.core';
import { Injectable } from '@angular/core';

@Injectable({
  providedIn: 'root',
})
export class MeasuringUnitsService {
  apiName = 'Default';
  

  createByInput = (input: CreateOrEditMeasuringUnitDto, config?: Partial<Rest.Config>) =>
    this.restService.request<any, void>({
      method: 'POST',
      url: '/api/app/measuring-units',
      body: input,
    },
    { apiName: this.apiName,...config });
  

  createOrEditByInput = (input: CreateOrEditMeasuringUnitDto, config?: Partial<Rest.Config>) =>
    this.restService.request<any, void>({
      method: 'POST',
      url: '/api/app/measuring-units/or-edit',
      body: input,
    },
    { apiName: this.apiName,...config });
  

  delete = (Id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, void>({
      method: 'DELETE',
      url: '/api/app/measuring-units',
      params: { id: Id },
    },
    { apiName: this.apiName,...config });
  

  getAll = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, PagedResultDto<GetMeasuringUnitForViewDto>>({
      method: 'GET',
      url: '/api/app/measuring-units',
    },
    { apiName: this.apiName,...config });
  

  getMeasuringUnitForEditById = (Id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, GetMeasuringUnitForEditOutput>({
      method: 'GET',
      url: `/api/app/measuring-units/measuring-unit-for-edit/${Id}`,
    },
    { apiName: this.apiName,...config });
  

  getMeasuringUnitForViewById = (id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, GetMeasuringUnitForViewDto>({
      method: 'GET',
      url: `/api/app/measuring-units/${id}/measuring-unit-for-view`,
    },
    { apiName: this.apiName,...config });
  

  updateByInput = (input: CreateOrEditMeasuringUnitDto, config?: Partial<Rest.Config>) =>
    this.restService.request<any, void>({
      method: 'PUT',
      url: '/api/app/measuring-units',
      body: input,
    },
    { apiName: this.apiName,...config });

  constructor(private restService: RestService) {}
}
