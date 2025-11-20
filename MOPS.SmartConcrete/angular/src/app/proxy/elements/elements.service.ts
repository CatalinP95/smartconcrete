import type { CreateOrEditElementDto, GetElementForEditOutput, GetElementForViewDto } from './dtos/models';
import { RestService, Rest } from '@abp/ng.core';
import type { PagedResultDto } from '@abp/ng.core';
import { Injectable } from '@angular/core';

@Injectable({
  providedIn: 'root',
})
export class ElementsService {
  apiName = 'Default';
  

  createOrEditByInput = (input: CreateOrEditElementDto, config?: Partial<Rest.Config>) =>
    this.restService.request<any, void>({
      method: 'POST',
      url: '/api/app/elements/or-edit',
      body: input,
    },
    { apiName: this.apiName,...config });
  

  delete = (Id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, void>({
      method: 'DELETE',
      url: '/api/app/elements',
      params: { id: Id },
    },
    { apiName: this.apiName,...config });
  

  getAll = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, PagedResultDto<GetElementForViewDto>>({
      method: 'GET',
      url: '/api/app/elements',
    },
    { apiName: this.apiName,...config });
  

  getElementForEditById = (Id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, GetElementForEditOutput>({
      method: 'GET',
      url: `/api/app/elements/element-for-edit/${Id}`,
    },
    { apiName: this.apiName,...config });

  constructor(private restService: RestService) {}
}
