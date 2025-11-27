import type { CreateOrEditOrderXStationDto, GetOrderXStationForEditOutput, GetOrderXStationForViewDto, OrderXStationOrderLookupTableDto, OrderXStationStationLookupTableDto } from './dtos/models';
import { RestService, Rest } from '@abp/ng.core';
import type { PagedResultDto } from '@abp/ng.core';
import { Injectable } from '@angular/core';
import type { ResponseOrderId } from '../orders/dtos/models';

@Injectable({
  providedIn: 'root',
})
export class OrderXStationsService {
  apiName = 'Default';
  

  createOrEditByInput = (input: CreateOrEditOrderXStationDto, config?: Partial<Rest.Config>) =>
    this.restService.request<any, ResponseOrderId>({
      method: 'POST',
      url: '/api/app/order-xStations/or-edit',
      body: input,
    },
    { apiName: this.apiName,...config });
  

  delete = (id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, void>({
      method: 'DELETE',
      url: `/api/app/order-xStations/${id}`,
    },
    { apiName: this.apiName,...config });
  

  getAll = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, PagedResultDto<GetOrderXStationForViewDto>>({
      method: 'GET',
      url: '/api/app/order-xStations',
    },
    { apiName: this.apiName,...config });
  

  getAllOrderForTableDropdown = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, OrderXStationOrderLookupTableDto[]>({
      method: 'GET',
      url: '/api/app/order-xStations/order-for-table-dropdown',
    },
    { apiName: this.apiName,...config });
  

  getAllStationForTableDropdown = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, OrderXStationStationLookupTableDto[]>({
      method: 'GET',
      url: '/api/app/order-xStations/station-for-table-dropdown',
    },
    { apiName: this.apiName,...config });
  

  getOrderXStationForEditById = (id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, GetOrderXStationForEditOutput>({
      method: 'GET',
      url: `/api/app/order-xStations/${id}/order-xStation-for-edit`,
    },
    { apiName: this.apiName,...config });
  

  getOrderXStationForViewById = (id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, GetOrderXStationForViewDto>({
      method: 'GET',
      url: `/api/app/order-xStations/${id}/order-xStation-for-view`,
    },
    { apiName: this.apiName,...config });

  constructor(private restService: RestService) {}
}
