import type { CreateOrEditStatusTypeDto, GetStatusTypeForEditOutput, GetStatusTypeForViewDto } from './dtos/models';
import { RestService, Rest } from '@abp/ng.core';
import type { PagedResultDto } from '@abp/ng.core';
import { Injectable } from '@angular/core';

@Injectable({
  providedIn: 'root',
})
export class StatusTypesService {
  apiName = 'Default';
  

  createOrEditByInput = (input: CreateOrEditStatusTypeDto, config?: Partial<Rest.Config>) =>
    this.restService.request<any, void>({
      method: 'POST',
      url: '/api/app/status-types/or-edit',
      body: input,
    },
    { apiName: this.apiName,...config });
  

  delete = (Id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, void>({
      method: 'DELETE',
      url: '/api/app/status-types',
      params: { id: Id },
    },
    { apiName: this.apiName,...config });
  

  getAll = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, PagedResultDto<GetStatusTypeForViewDto>>({
      method: 'GET',
      url: '/api/app/status-types',
    },
    { apiName: this.apiName,...config });
  

  getStatusTypeForEditById = (Id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, GetStatusTypeForEditOutput>({
      method: 'GET',
      url: `/api/app/status-types/status-type-for-edit/${Id}`,
    },
    { apiName: this.apiName,...config });

  constructor(private restService: RestService) {}
}
