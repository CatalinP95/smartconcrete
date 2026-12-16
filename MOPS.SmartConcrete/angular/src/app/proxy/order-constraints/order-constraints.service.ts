import type { AnalyzeMessageInput, AnalyzeMessageOutput, GetAllOrderConstraintsInput, OrderConstraintDto } from './dtos/models';
import { RestService, Rest } from '@abp/ng.core';
import { Injectable } from '@angular/core';

@Injectable({
  providedIn: 'root',
})
export class OrderConstraintsService {
  apiName = 'Default';


  analyze = (input: AnalyzeMessageInput, config?: Partial<Rest.Config>) =>
    this.restService.request<any, AnalyzeMessageOutput>({
      method: 'POST',
      url: '/api/app/order-constraints/analyze',
      body: input,
    },
    { apiName: this.apiName,...config });


  apply = (id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, OrderConstraintDto>({
      method: 'POST',
      url: `/api/app/order-constraints/${id}/apply`,
    },
    { apiName: this.apiName,...config });


  getAll = (input: GetAllOrderConstraintsInput, config?: Partial<Rest.Config>) =>
    this.restService.request<any, OrderConstraintDto[]>({
      method: 'GET',
      url: '/api/app/order-constraints',
      params: { stateFilter: input.stateFilter },
    },
    { apiName: this.apiName,...config });


  reject = (id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, OrderConstraintDto>({
      method: 'POST',
      url: `/api/app/order-constraints/${id}/reject`,
    },
    { apiName: this.apiName,...config });


  resolve = (id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, OrderConstraintDto>({
      method: 'POST',
      url: `/api/app/order-constraints/${id}/resolve`,
    },
    { apiName: this.apiName,...config });

  constructor(private restService: RestService) {}
}
