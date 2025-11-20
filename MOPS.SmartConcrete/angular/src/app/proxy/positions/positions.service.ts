import type { CreateOrEditPositionDto, GetPositionForEditOutput, GetPositionForViewDto } from './dtos/models';
import { RestService, Rest } from '@abp/ng.core';
import type { PagedResultDto } from '@abp/ng.core';
import { Injectable } from '@angular/core';

@Injectable({
  providedIn: 'root',
})
export class PositionsService {
  apiName = 'Default';
  

  createOrEditByInput = (input: CreateOrEditPositionDto, config?: Partial<Rest.Config>) =>
    this.restService.request<any, void>({
      method: 'POST',
      url: '/api/app/positions/or-edit',
      body: input,
    },
    { apiName: this.apiName,...config });
  

  delete = (Id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, void>({
      method: 'DELETE',
      url: '/api/app/positions',
      params: { id: Id },
    },
    { apiName: this.apiName,...config });
  

  getAll = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, PagedResultDto<GetPositionForViewDto>>({
      method: 'GET',
      url: '/api/app/positions',
    },
    { apiName: this.apiName,...config });
  

  getPositionForEditById = (Id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, GetPositionForEditOutput>({
      method: 'GET',
      url: `/api/app/positions/position-for-edit/${Id}`,
    },
    { apiName: this.apiName,...config });
  

  getPositionForViewById = (id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, GetPositionForViewDto>({
      method: 'GET',
      url: `/api/app/positions/${id}/position-for-view`,
    },
    { apiName: this.apiName,...config });

  constructor(private restService: RestService) {}
}
