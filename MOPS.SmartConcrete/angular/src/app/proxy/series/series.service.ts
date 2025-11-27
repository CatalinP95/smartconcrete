import type { CreateOrEditSerieDto, GetSerieForEditOutput, GetSerieForViewDto, SerieStationLookupTableDto } from './dtos/models';
import { RestService, Rest } from '@abp/ng.core';
import type { PagedResultDto } from '@abp/ng.core';
import { Injectable } from '@angular/core';

@Injectable({
  providedIn: 'root',
})
export class SeriesService {
  apiName = 'Default';
  

  createOrEditByInput = (input: CreateOrEditSerieDto, config?: Partial<Rest.Config>) =>
    this.restService.request<any, void>({
      method: 'POST',
      url: '/api/app/series/or-edit',
      body: input,
    },
    { apiName: this.apiName,...config });
  

  delete = (Id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, void>({
      method: 'DELETE',
      url: '/api/app/series',
      params: { id: Id },
    },
    { apiName: this.apiName,...config });
  

  getAll = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, PagedResultDto<GetSerieForViewDto>>({
      method: 'GET',
      url: '/api/app/series',
    },
    { apiName: this.apiName,...config });
  

  getAllStationForTableDropdown = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, SerieStationLookupTableDto[]>({
      method: 'GET',
      url: '/api/app/series/station-for-table-dropdown',
    },
    { apiName: this.apiName,...config });
  

  getSerieForEditById = (Id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, GetSerieForEditOutput>({
      method: 'GET',
      url: `/api/app/series/serie-for-edit/${Id}`,
    },
    { apiName: this.apiName,...config });
  

  getSerieForViewById = (id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, GetSerieForViewDto>({
      method: 'GET',
      url: `/api/app/series/${id}/serie-for-view`,
    },
    { apiName: this.apiName,...config });

  constructor(private restService: RestService) {}
}
