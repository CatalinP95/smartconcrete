import type { CreateOrEditProductDto, GetProductForEditOutput, GetProductForViewDto, ProductLookupTableDto } from './dtos/models';
import { RestService, Rest } from '@abp/ng.core';
import type { PagedResultDto } from '@abp/ng.core';
import { Injectable } from '@angular/core';
import type { ItemTypeDto } from '../item-types/dtos/models';
import type { MeasuringUnitDto } from '../measuring-units/dtos/models';

@Injectable({
  providedIn: 'root',
})
export class ProductsService {
  apiName = 'Default';
  

  createOrEditByInput = (input: CreateOrEditProductDto, config?: Partial<Rest.Config>) =>
    this.restService.request<any, void>({
      method: 'POST',
      url: '/api/app/products/or-edit',
      body: input,
    },
    { apiName: this.apiName,...config });
  

  delete = (Id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, void>({
      method: 'DELETE',
      url: '/api/app/products',
      params: { id: Id },
    },
    { apiName: this.apiName,...config });
  

  getAll = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, PagedResultDto<GetProductForViewDto>>({
      method: 'GET',
      url: '/api/app/products',
    },
    { apiName: this.apiName,...config });
  

  getAllItemTypeForTableDropdown = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, ItemTypeDto[]>({
      method: 'GET',
      url: '/api/app/products/item-type-for-table-dropdown',
    },
    { apiName: this.apiName,...config });
  

  getAllMeasuringUnitForTableDropdown = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, MeasuringUnitDto[]>({
      method: 'GET',
      url: '/api/app/products/measuring-unit-for-table-dropdown',
    },
    { apiName: this.apiName,...config });
  

  getAllProductsForTableDropdown = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, ProductLookupTableDto[]>({
      method: 'GET',
      url: '/api/app/products/products-for-table-dropdown',
    },
    { apiName: this.apiName,...config });
  

  getProductForEditById = (Id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, GetProductForEditOutput>({
      method: 'GET',
      url: `/api/app/products/product-for-edit/${Id}`,
    },
    { apiName: this.apiName,...config });
  

  getProductForViewById = (id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, GetProductForViewDto>({
      method: 'GET',
      url: `/api/app/products/${id}/product-for-view`,
    },
    { apiName: this.apiName,...config });

  constructor(private restService: RestService) {}
}
