import type { CreateOrEditItemTypeDto, GetItemTypeForEditOutput, GetItemTypeForViewDto } from './dtos/models';
import { RestService, Rest } from '@abp/ng.core';
import type { PagedResultDto } from '@abp/ng.core';
import { Injectable } from '@angular/core';

@Injectable({
  providedIn: 'root',
})
export class ItemTypesService {
  apiName = 'Default';
  

  createByInput = (input: CreateOrEditItemTypeDto, config?: Partial<Rest.Config>) =>
    this.restService.request<any, void>({
      method: 'POST',
      url: '/api/app/item-types',
      body: input,
    },
    { apiName: this.apiName,...config });
  

  createOrEditByInput = (input: CreateOrEditItemTypeDto, config?: Partial<Rest.Config>) =>
    this.restService.request<any, void>({
      method: 'POST',
      url: '/api/app/item-types/or-edit',
      body: input,
    },
    { apiName: this.apiName,...config });
  

  delete = (Id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, void>({
      method: 'DELETE',
      url: '/api/app/item-types',
      params: { id: Id },
    },
    { apiName: this.apiName,...config });
  

  getAll = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, PagedResultDto<GetItemTypeForViewDto>>({
      method: 'GET',
      url: '/api/app/item-types',
    },
    { apiName: this.apiName,...config });
  

  getItemTypeForEditById = (Id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, GetItemTypeForEditOutput>({
      method: 'GET',
      url: `/api/app/item-types/item-type-for-edit/${Id}`,
    },
    { apiName: this.apiName,...config });
  

  getItemTypeForViewById = (id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, GetItemTypeForViewDto>({
      method: 'GET',
      url: `/api/app/item-types/${id}/item-type-for-view`,
    },
    { apiName: this.apiName,...config });
  

  updateByInput = (input: CreateOrEditItemTypeDto, config?: Partial<Rest.Config>) =>
    this.restService.request<any, void>({
      method: 'PUT',
      url: '/api/app/item-types',
      body: input,
    },
    { apiName: this.apiName,...config });

  constructor(private restService: RestService) {}
}
