import type { AddressClientListLookupTableDto, CreateOrEditAddressDto, GetAddressForEditOutput, GetAddressForViewDto } from './dtos/models';
import { RestService, Rest } from '@abp/ng.core';
import type { PagedResultDto } from '@abp/ng.core';
import { Injectable } from '@angular/core';

@Injectable({
  providedIn: 'root',
})
export class AddressesService {
  apiName = 'Default';
  

  createByInput = (input: CreateOrEditAddressDto, config?: Partial<Rest.Config>) =>
    this.restService.request<any, void>({
      method: 'POST',
      url: '/api/app/addresses',
      body: input,
    },
    { apiName: this.apiName,...config });
  

  createOrEditByInput = (input: CreateOrEditAddressDto, config?: Partial<Rest.Config>) =>
    this.restService.request<any, void>({
      method: 'POST',
      url: '/api/app/addresses/or-edit',
      body: input,
    },
    { apiName: this.apiName,...config });
  

  delete = (Id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, void>({
      method: 'DELETE',
      url: '/api/app/addresses',
      params: { id: Id },
    },
    { apiName: this.apiName,...config });
  

  getAddressForEditById = (Id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, GetAddressForEditOutput>({
      method: 'GET',
      url: `/api/app/addresses/address-for-edit/${Id}`,
    },
    { apiName: this.apiName,...config });
  

  getAddressForViewById = (id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, GetAddressForViewDto>({
      method: 'GET',
      url: `/api/app/addresses/${id}/address-for-view`,
    },
    { apiName: this.apiName,...config });
  

  getAll = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, PagedResultDto<GetAddressForViewDto>>({
      method: 'GET',
      url: '/api/app/addresses',
    },
    { apiName: this.apiName,...config });
  

  getAllClientListForTableDropdown = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, AddressClientListLookupTableDto[]>({
      method: 'GET',
      url: '/api/app/addresses/client-list-for-table-dropdown',
    },
    { apiName: this.apiName,...config });
  

  updateByInput = (input: CreateOrEditAddressDto, config?: Partial<Rest.Config>) =>
    this.restService.request<any, void>({
      method: 'PUT',
      url: '/api/app/addresses',
      body: input,
    },
    { apiName: this.apiName,...config });

  constructor(private restService: RestService) {}
}
