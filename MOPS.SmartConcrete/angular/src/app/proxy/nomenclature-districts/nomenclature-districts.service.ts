import type { CreateOrEditNomenclatureDistrictDto, GetNomenclatureDistrictForEditOutput, GetNomenclatureDistrictForViewDto, NomenclatureDistrictDto } from './dtos/models';
import { RestService, Rest } from '@abp/ng.core';
import { Injectable } from '@angular/core';

@Injectable({
  providedIn: 'root',
})
export class NomenclatureDistrictsService {
  apiName = 'Default';
  

  createOrEditByInput = (input: CreateOrEditNomenclatureDistrictDto, config?: Partial<Rest.Config>) =>
    this.restService.request<any, void>({
      method: 'POST',
      url: '/api/app/nomenclature-districts/or-edit',
      body: input,
    },
    { apiName: this.apiName,...config });
  

  delete = (Id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, void>({
      method: 'DELETE',
      url: '/api/app/nomenclature-districts',
      params: { id: Id },
    },
    { apiName: this.apiName,...config });
  

  getAll = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, NomenclatureDistrictDto[]>({
      method: 'GET',
      url: '/api/app/nomenclature-districts',
    },
    { apiName: this.apiName,...config });
  

  getNomenclatureDistrictForEditById = (Id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, GetNomenclatureDistrictForEditOutput>({
      method: 'GET',
      url: `/api/app/nomenclature-districts/nomenclature-district-for-edit/${Id}`,
    },
    { apiName: this.apiName,...config });
  

  getNomenclatureDistrictForViewById = (id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, GetNomenclatureDistrictForViewDto>({
      method: 'GET',
      url: `/api/app/nomenclature-districts/${id}/nomenclature-district-for-view`,
    },
    { apiName: this.apiName,...config });

  constructor(private restService: RestService) {}
}
