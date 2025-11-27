import type { CreateOrEditStatusDto, GetStatusForEditOutput, GetStatusForViewDto, StatusStatusTypeLookupTableDto } from './dtos/models';
import { RestService, Rest } from '@abp/ng.core';
import type { PagedResultDto } from '@abp/ng.core';
import { Injectable } from '@angular/core';

@Injectable({
  providedIn: 'root',
})
export class StatusesService {
  apiName = 'Default';
  

  createOrEditByInput = (input: CreateOrEditStatusDto, config?: Partial<Rest.Config>) =>
    this.restService.request<any, void>({
      method: 'POST',
      url: '/api/app/statuses/or-edit',
      body: input,
    },
    { apiName: this.apiName,...config });
  

  delete = (Id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, void>({
      method: 'DELETE',
      url: '/api/app/statuses',
      params: { id: Id },
    },
    { apiName: this.apiName,...config });
  

  getAll = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, PagedResultDto<GetStatusForViewDto>>({
      method: 'GET',
      url: '/api/app/statuses',
    },
    { apiName: this.apiName,...config });
  

  getAllStatusTypeForTableDropdown = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, StatusStatusTypeLookupTableDto[]>({
      method: 'GET',
      url: '/api/app/statuses/status-type-for-table-dropdown',
    },
    { apiName: this.apiName,...config });
  

  getStatusForEditById = (Id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, GetStatusForEditOutput>({
      method: 'GET',
      url: `/api/app/statuses/status-for-edit/${Id}`,
    },
    { apiName: this.apiName,...config });
  

  getStatusForViewById = (id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, GetStatusForViewDto>({
      method: 'GET',
      url: `/api/app/statuses/${id}/status-for-view`,
    },
    { apiName: this.apiName,...config });

  constructor(private restService: RestService) {}
}
