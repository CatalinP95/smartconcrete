import type { CreateOrEditStationDto, GetStationForEditOutput, GetStationForViewDto } from './dtos/models';
import { RestService, Rest } from '@abp/ng.core';
import type { PagedResultDto } from '@abp/ng.core';
import { Injectable } from '@angular/core';

@Injectable({
  providedIn: 'root',
})
export class StationsService {
  apiName = 'Default';
  

  createOrEditByInput = (input: CreateOrEditStationDto, config?: Partial<Rest.Config>) =>
    this.restService.request<any, void>({
      method: 'POST',
      url: '/api/app/stations/or-edit',
      body: input,
    },
    { apiName: this.apiName,...config });
  

  delete = (Id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, void>({
      method: 'DELETE',
      url: '/api/app/stations',
      params: { id: Id },
    },
    { apiName: this.apiName,...config });
  

  getAll = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, PagedResultDto<GetStationForViewDto>>({
      method: 'GET',
      url: '/api/app/stations',
    },
    { apiName: this.apiName,...config });
  

  getStationForEditById = (Id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, GetStationForEditOutput>({
      method: 'GET',
      url: `/api/app/stations/station-for-edit/${Id}`,
    },
    { apiName: this.apiName,...config });
  

  getStationForViewById = (id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, GetStationForViewDto>({
      method: 'GET',
      url: `/api/app/stations/${id}/station-for-view`,
    },
    { apiName: this.apiName,...config });

  constructor(private restService: RestService) {}
}
