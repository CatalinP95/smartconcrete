import type { CreateOrEditProductDto, GetProductForEditOutput, GetProductForViewDto, ProductLookupTableDto } from './dtos/models';
import { RestService, Rest } from '@abp/ng.core';
import type { PagedResultDto } from '@abp/ng.core';
import { Injectable } from '@angular/core';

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
