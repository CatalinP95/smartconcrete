import type { CreateOrEditNomenclatureCityDto, GetNomenclatureCityForEditOutput, GetNomenclatureCityForViewDto, NomenclatureCityDto } from './dtos/models';
import { RestService, Rest } from '@abp/ng.core';
import { Injectable } from '@angular/core';

@Injectable({
  providedIn: 'root',
})
export class NomenclatureCitiesService {
  apiName = 'Default';
  

  createOrEditByInput = (input: CreateOrEditNomenclatureCityDto, config?: Partial<Rest.Config>) =>
    this.restService.request<any, void>({
      method: 'POST',
      url: '/api/app/nomenclature-cities/or-edit',
      body: input,
    },
    { apiName: this.apiName,...config });
  

  delete = (Id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, void>({
      method: 'DELETE',
      url: '/api/app/nomenclature-cities',
      params: { id: Id },
    },
    { apiName: this.apiName,...config });
  

  getAll = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, NomenclatureCityDto[]>({
      method: 'GET',
      url: '/api/app/nomenclature-cities',
    },
    { apiName: this.apiName,...config });
  

  getAllByDistrictByDistrictId = (districtId: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, NomenclatureCityDto[]>({
      method: 'GET',
      url: `/api/app/nomenclature-cities/by-district/${districtId}`,
    },
    { apiName: this.apiName,...config });
  

  getAllCitiesBySelectedDistrictByDistrictListId = (districtListId: string[], config?: Partial<Rest.Config>) =>
    this.restService.request<any, NomenclatureCityDto[]>({
      method: 'GET',
      url: `/api/app/nomenclature-cities/cities-by-selected-district/${districtListId}`,
    },
    { apiName: this.apiName,...config });
  

  getNomenclatureCityForEditById = (Id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, GetNomenclatureCityForEditOutput>({
      method: 'GET',
      url: `/api/app/nomenclature-cities/nomenclature-city-for-edit/${Id}`,
    },
    { apiName: this.apiName,...config });
  

  getNomenclatureCityForViewById = (id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, GetNomenclatureCityForViewDto>({
      method: 'GET',
      url: `/api/app/nomenclature-cities/${id}/nomenclature-city-for-view`,
    },
    { apiName: this.apiName,...config });

  constructor(private restService: RestService) {}
}
