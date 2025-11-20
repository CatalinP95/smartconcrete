import type { CreateOrEditDriverDto, DriverCarLookupTableDto, DriverPositionLookupTableDto, GetDriverForEditOutput, GetDriverForViewDto } from './dtos/models';
import { RestService, Rest } from '@abp/ng.core';
import type { PagedResultDto } from '@abp/ng.core';
import { Injectable } from '@angular/core';

@Injectable({
  providedIn: 'root',
})
export class DriversService {
  apiName = 'Default';
  

  createOrEditByInput = (input: CreateOrEditDriverDto, config?: Partial<Rest.Config>) =>
    this.restService.request<any, void>({
      method: 'POST',
      url: '/api/app/drivers/or-edit',
      body: input,
    },
    { apiName: this.apiName,...config });
  

  delete = (Id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, void>({
      method: 'DELETE',
      url: '/api/app/drivers',
      params: { id: Id },
    },
    { apiName: this.apiName,...config });
  

  getAll = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, PagedResultDto<GetDriverForViewDto>>({
      method: 'GET',
      url: '/api/app/drivers',
    },
    { apiName: this.apiName,...config });
  

  getAllCarForTableDropdown = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, DriverCarLookupTableDto[]>({
      method: 'GET',
      url: '/api/app/drivers/car-for-table-dropdown',
    },
    { apiName: this.apiName,...config });
  

  getAllPositionForTableDropdown = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, DriverPositionLookupTableDto[]>({
      method: 'GET',
      url: '/api/app/drivers/position-for-table-dropdown',
    },
    { apiName: this.apiName,...config });
  

  getDriverForEditById = (Id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, GetDriverForEditOutput>({
      method: 'GET',
      url: `/api/app/drivers/driver-for-edit/${Id}`,
    },
    { apiName: this.apiName,...config });
  

  getDriverForViewById = (id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, GetDriverForViewDto>({
      method: 'GET',
      url: `/api/app/drivers/${id}/driver-for-view`,
    },
    { apiName: this.apiName,...config });

  constructor(private restService: RestService) {}
}
