import type { CarDto, CreateUpdateCarDto } from './models';
import { RestService, Rest } from '@abp/ng.core';
import { Injectable } from '@angular/core';

@Injectable({
  providedIn: 'root',
})
export class CarService {
  apiName = 'Default';
  

  create = (input: CreateUpdateCarDto, config?: Partial<Rest.Config>) =>
    this.restService.request<any, CarDto>({
      method: 'POST',
      url: '/api/app/car',
      body: input,
    },
    { apiName: this.apiName,...config });
  

  delete = (id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, void>({
      method: 'DELETE',
      url: `/api/app/car/${id}`,
    },
    { apiName: this.apiName,...config });
  

  get = (id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, CarDto>({
      method: 'GET',
      url: `/api/app/car/${id}`,
    },
    { apiName: this.apiName,...config });
  

  getList = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, CarDto[]>({
      method: 'GET',
      url: '/api/app/car',
    },
    { apiName: this.apiName,...config });
  

  update = (id: string, input: CreateUpdateCarDto, config?: Partial<Rest.Config>) =>
    this.restService.request<any, CarDto>({
      method: 'PUT',
      url: `/api/app/car/${id}`,
      body: input,
    },
    { apiName: this.apiName,...config });

  constructor(private restService: RestService) {}
}
