import type {
  GetSupplyOrdersInput,
  MaterialStockDto,
  SupplyOrderDto,
  SupplyStatusDto,
  UpdateMaterialStockInput,
} from './models';
import { RestService, Rest } from '@abp/ng.core';
import { Injectable } from '@angular/core';

@Injectable({
  providedIn: 'root',
})
export class SupplyService {
  apiName = 'Default';

  getStocks = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, MaterialStockDto[]>({
      method: 'GET',
      url: '/api/app/supply/stocks',
    },
    { apiName: this.apiName, ...config });

  updateStock = (id: string, input: UpdateMaterialStockInput, config?: Partial<Rest.Config>) =>
    this.restService.request<any, MaterialStockDto>({
      method: 'PUT',
      url: `/api/app/supply/${id}/stock`,
      body: input,
    },
    { apiName: this.apiName, ...config });

  getOrders = (input: GetSupplyOrdersInput, config?: Partial<Rest.Config>) =>
    this.restService.request<any, SupplyOrderDto[]>({
      method: 'GET',
      url: '/api/app/supply/orders',
      params: { stateFilter: input.stateFilter, maxResultCount: input.maxResultCount },
    },
    { apiName: this.apiName, ...config });

  approve = (id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, SupplyOrderDto>({
      method: 'POST',
      url: `/api/app/supply/${id}/approve`,
    },
    { apiName: this.apiName, ...config });

  reject = (id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, SupplyOrderDto>({
      method: 'POST',
      url: `/api/app/supply/${id}/reject`,
    },
    { apiName: this.apiName, ...config });

  markDelivered = (id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, SupplyOrderDto>({
      method: 'POST',
      url: `/api/app/supply/${id}/mark-delivered`,
    },
    { apiName: this.apiName, ...config });

  run = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, SupplyStatusDto>({
      method: 'POST',
      url: '/api/app/supply/run',
    },
    { apiName: this.apiName, ...config });

  seedDemo = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, SupplyStatusDto>({
      method: 'POST',
      url: '/api/app/supply/seed-demo',
    },
    { apiName: this.apiName, ...config });

  getStatus = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, SupplyStatusDto>({
      method: 'GET',
      url: '/api/app/supply/status',
    },
    { apiName: this.apiName, ...config });

  constructor(private restService: RestService) {}
}
