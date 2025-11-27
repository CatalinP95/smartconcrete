import type { CreateOrEditDepartmentDto, GetDepartmentForEditOutput, GetDepartmentForViewDto } from './dtos/models';
import { RestService, Rest } from '@abp/ng.core';
import type { PagedResultDto } from '@abp/ng.core';
import { Injectable } from '@angular/core';

@Injectable({
  providedIn: 'root',
})
export class DepartmentsService {
  apiName = 'Default';
  

  createOrEditByInput = (input: CreateOrEditDepartmentDto, config?: Partial<Rest.Config>) =>
    this.restService.request<any, void>({
      method: 'POST',
      url: '/api/app/departments/or-edit',
      body: input,
    },
    { apiName: this.apiName,...config });
  

  delete = (Id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, void>({
      method: 'DELETE',
      url: '/api/app/departments',
      params: { id: Id },
    },
    { apiName: this.apiName,...config });
  

  getAll = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, PagedResultDto<GetDepartmentForViewDto>>({
      method: 'GET',
      url: '/api/app/departments',
    },
    { apiName: this.apiName,...config });
  

  getDepartmentForEditById = (Id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, GetDepartmentForEditOutput>({
      method: 'GET',
      url: `/api/app/departments/department-for-edit/${Id}`,
    },
    { apiName: this.apiName,...config });

  constructor(private restService: RestService) {}
}
