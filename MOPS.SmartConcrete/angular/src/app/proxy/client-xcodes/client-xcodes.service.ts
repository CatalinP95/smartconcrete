import type { ClientXCodeClientListLookupTableDto, ClientXCodeProductLookupTableDto, CreateOrEditClientXCodeDto, GetClientXCodeForEditOutput, GetClientXCodeForViewDto } from './dtos/models';
import { RestService, Rest } from '@abp/ng.core';
import type { PagedResultDto } from '@abp/ng.core';
import { Injectable } from '@angular/core';

@Injectable({
  providedIn: 'root',
})
export class ClientXCodesService {
  apiName = 'Default';
  

  createOrEditByInput = (input: CreateOrEditClientXCodeDto, config?: Partial<Rest.Config>) =>
    this.restService.request<any, void>({
      method: 'POST',
      url: '/api/app/client-xCodes/or-edit',
      body: input,
    },
    { apiName: this.apiName,...config });
  

  delete = (Id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, void>({
      method: 'DELETE',
      url: '/api/app/client-xCodes',
      params: { id: Id },
    },
    { apiName: this.apiName,...config });
  

  getAll = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, PagedResultDto<GetClientXCodeForViewDto>>({
      method: 'GET',
      url: '/api/app/client-xCodes',
    },
    { apiName: this.apiName,...config });
  

  getAllClientListForTableDropdown = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, ClientXCodeClientListLookupTableDto[]>({
      method: 'GET',
      url: '/api/app/client-xCodes/client-list-for-table-dropdown',
    },
    { apiName: this.apiName,...config });
  

  getAllProductForTableDropdown = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, ClientXCodeProductLookupTableDto[]>({
      method: 'GET',
      url: '/api/app/client-xCodes/product-for-table-dropdown',
    },
    { apiName: this.apiName,...config });
  

  getClientXCodeForEditById = (Id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, GetClientXCodeForEditOutput>({
      method: 'GET',
      url: `/api/app/client-xCodes/client-xCode-for-edit/${Id}`,
    },
    { apiName: this.apiName,...config });

  constructor(private restService: RestService) {}
}
