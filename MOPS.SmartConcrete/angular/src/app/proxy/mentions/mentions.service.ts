import type { CreateOrEditMentionDto, GetMentionForEditOutput, GetMentionForViewDto, MentionStationLookupTableDto } from './dtos/models';
import type { ResponseCheck } from './models';
import { RestService, Rest } from '@abp/ng.core';
import type { PagedResultDto } from '@abp/ng.core';
import { Injectable } from '@angular/core';
import type { ResponseOrderId } from '../orders/dtos/models';

@Injectable({
  providedIn: 'root',
})
export class MentionsService {
  apiName = 'Default';
  

  checkIfExistByInputAndIsEdit = (input: CreateOrEditMentionDto, isEdit: boolean, config?: Partial<Rest.Config>) =>
    this.restService.request<any, ResponseCheck>({
      method: 'POST',
      url: '/api/app/mentions/check-if-exist',
      params: { isEdit },
      body: input,
    },
    { apiName: this.apiName,...config });
  

  createOrEditByInput = (input: CreateOrEditMentionDto, config?: Partial<Rest.Config>) =>
    this.restService.request<any, ResponseOrderId>({
      method: 'POST',
      url: '/api/app/mentions/or-edit',
      body: input,
    },
    { apiName: this.apiName,...config });
  

  delete = (Id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, void>({
      method: 'DELETE',
      url: '/api/app/mentions',
      params: { id: Id },
    },
    { apiName: this.apiName,...config });
  

  getAll = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, PagedResultDto<GetMentionForViewDto>>({
      method: 'GET',
      url: '/api/app/mentions',
    },
    { apiName: this.apiName,...config });
  

  getAllStationForTableDropdown = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, MentionStationLookupTableDto[]>({
      method: 'GET',
      url: '/api/app/mentions/station-for-table-dropdown',
    },
    { apiName: this.apiName,...config });
  

  getMentionForEditById = (Id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, GetMentionForEditOutput>({
      method: 'GET',
      url: `/api/app/mentions/mention-for-edit/${Id}`,
    },
    { apiName: this.apiName,...config });
  

  getMentionForViewById = (id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, GetMentionForViewDto>({
      method: 'GET',
      url: `/api/app/mentions/${id}/mention-for-view`,
    },
    { apiName: this.apiName,...config });

  constructor(private restService: RestService) {}
}
