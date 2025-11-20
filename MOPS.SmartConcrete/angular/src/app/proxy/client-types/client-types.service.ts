import type { CreateOrEditClientTypeDto, GetClientTypeForEditOutput, GetClientTypeForViewDto } from './dtos/models';
import { RestService, Rest } from '@abp/ng.core';
import type { PagedResultDto } from '@abp/ng.core';
import { Injectable } from '@angular/core';

@Injectable({
  providedIn: 'root',
})
export class ClientTypesService {
  apiName = 'Default';
  

  createOrEditByInput = (input: CreateOrEditClientTypeDto, config?: Partial<Rest.Config>) =>
    this.restService.request<any, void>({
      method: 'POST',
      url: '/api/app/client-types/or-edit',
      body: input,
    },
    { apiName: this.apiName,...config });
  

  delete = (Id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, void>({
      method: 'DELETE',
      url: '/api/app/client-types',
      params: { id: Id },
    },
    { apiName: this.apiName,...config });
  

  getAll = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, PagedResultDto<GetClientTypeForViewDto>>({
      method: 'GET',
      url: '/api/app/client-types',
    },
    { apiName: this.apiName,...config });
  

  getClientTypeForEditById = (Id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, GetClientTypeForEditOutput>({
      method: 'GET',
      url: `/api/app/client-types/client-type-for-edit/${Id}`,
    },
    { apiName: this.apiName,...config });

  constructor(private restService: RestService) {}
}
