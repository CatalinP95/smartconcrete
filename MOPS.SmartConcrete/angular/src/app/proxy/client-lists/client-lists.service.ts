import type { ClientListPartnerLookupTableDto, CreateOrEditClientListDto, GetClientListForEditOutput, GetClientListForViewDto, Response } from './dtos/models';
import { RestService, Rest } from '@abp/ng.core';
import { Injectable } from '@angular/core';
import type { ProductLookupTableDto } from '../products/dtos/models';

@Injectable({
  providedIn: 'root',
})
export class ClientListsService {
  apiName = 'Default';
  

  createOrEditByInput = (input: CreateOrEditClientListDto, config?: Partial<Rest.Config>) =>
    this.restService.request<any, Response>({
      method: 'POST',
      url: '/api/app/client-lists/or-edit',
      body: input,
    },
    { apiName: this.apiName,...config });
  

  delete = (Id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, void>({
      method: 'DELETE',
      url: '/api/app/client-lists',
      params: { id: Id },
    },
    { apiName: this.apiName,...config });
  

  getAll = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, GetClientListForViewDto[]>({
      method: 'GET',
      url: '/api/app/client-lists',
    },
    { apiName: this.apiName,...config });
  

  getAllPartnerForTableDropdown = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, ClientListPartnerLookupTableDto[]>({
      method: 'GET',
      url: '/api/app/client-lists/partner-for-table-dropdown',
    },
    { apiName: this.apiName,...config });
  

  getAllProductForTableDropdown = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, ProductLookupTableDto[]>({
      method: 'GET',
      url: '/api/app/client-lists/product-for-table-dropdown',
    },
    { apiName: this.apiName,...config });
  

  getClientByClientId = (clientId: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, GetClientListForViewDto>({
      method: 'GET',
      url: `/api/app/client-lists/client/${clientId}`,
    },
    { apiName: this.apiName,...config });
  

  getClientListByCustomerStatusIdAndDateFilterAndPage = (CustomerStatusId: number, DateFilter: string, page: number, config?: Partial<Rest.Config>) =>
    this.restService.request<any, GetClientListForViewDto[]>({
      method: 'GET',
      url: `/api/app/client-lists/client-list/${CustomerStatusId}`,
      params: { dateFilter: DateFilter, page },
    },
    { apiName: this.apiName,...config });
  

  getClientListForEditById = (Id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, GetClientListForEditOutput>({
      method: 'GET',
      url: `/api/app/client-lists/client-list-for-edit/${Id}`,
    },
    { apiName: this.apiName,...config });

  constructor(private restService: RestService) {}
}
