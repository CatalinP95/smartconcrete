import type { ContactListClientListLookupTableDto, CreateOrEditContactListDto, GetContactListForEditOutput, GetContactListForViewDto } from './dtos/models';
import { RestService, Rest } from '@abp/ng.core';
import type { PagedResultDto } from '@abp/ng.core';
import { Injectable } from '@angular/core';

@Injectable({
  providedIn: 'root',
})
export class ContactListsService {
  apiName = 'Default';
  

  createOrEditByInput = (input: CreateOrEditContactListDto, config?: Partial<Rest.Config>) =>
    this.restService.request<any, void>({
      method: 'POST',
      url: '/api/app/contact-lists/or-edit',
      body: input,
    },
    { apiName: this.apiName,...config });
  

  delete = (Id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, void>({
      method: 'DELETE',
      url: '/api/app/contact-lists',
      params: { id: Id },
    },
    { apiName: this.apiName,...config });
  

  getAll = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, PagedResultDto<GetContactListForViewDto>>({
      method: 'GET',
      url: '/api/app/contact-lists',
    },
    { apiName: this.apiName,...config });
  

  getAllClientListForTableDropdown = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, ContactListClientListLookupTableDto[]>({
      method: 'GET',
      url: '/api/app/contact-lists/client-list-for-table-dropdown',
    },
    { apiName: this.apiName,...config });
  

  getContactListForEditById = (Id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, GetContactListForEditOutput>({
      method: 'GET',
      url: `/api/app/contact-lists/contact-list-for-edit/${Id}`,
    },
    { apiName: this.apiName,...config });

  constructor(private restService: RestService) {}
}
