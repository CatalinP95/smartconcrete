import type { CreateOrEditPartnerDto, GetPartnerForEditOutput, GetPartnerForViewDto } from './dtos/models';
import { RestService, Rest } from '@abp/ng.core';
import type { PagedResultDto } from '@abp/ng.core';
import { Injectable } from '@angular/core';

@Injectable({
  providedIn: 'root',
})
export class PartnersService {
  apiName = 'Default';
  

  createOrEditByInput = (input: CreateOrEditPartnerDto, config?: Partial<Rest.Config>) =>
    this.restService.request<any, void>({
      method: 'POST',
      url: '/api/app/partners/or-edit',
      body: input,
    },
    { apiName: this.apiName,...config });
  

  delete = (Id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, void>({
      method: 'DELETE',
      url: '/api/app/partners',
      params: { id: Id },
    },
    { apiName: this.apiName,...config });
  

  getAll = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, PagedResultDto<GetPartnerForViewDto>>({
      method: 'GET',
      url: '/api/app/partners',
    },
    { apiName: this.apiName,...config });
  

  getPartnerForEditById = (Id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, GetPartnerForEditOutput>({
      method: 'GET',
      url: `/api/app/partners/partner-for-edit/${Id}`,
    },
    { apiName: this.apiName,...config });
  

  getPartnerForViewById = (id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, GetPartnerForViewDto>({
      method: 'GET',
      url: `/api/app/partners/${id}/partner-for-view`,
    },
    { apiName: this.apiName,...config });

  constructor(private restService: RestService) {}
}
