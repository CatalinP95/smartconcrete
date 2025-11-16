import type { AnafsAppService_ResponseAnaf } from './models';
import { RestService, Rest } from '@abp/ng.core';
import { Injectable } from '@angular/core';

@Injectable({
  providedIn: 'root',
})
export class AnafsService {
  apiName = 'Default';
  

  getReportByCui = (Cui: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, AnafsAppService_ResponseAnaf>({
      method: 'GET',
      url: '/api/app/anafs/report',
      params: { cui: Cui },
    },
    { apiName: this.apiName,...config });

  constructor(private restService: RestService) {}
}
