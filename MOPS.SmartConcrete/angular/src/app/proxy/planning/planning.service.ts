import type { CapacitySettingsDto, GetLookaheadInput, LookaheadDto } from './models';
import { RestService, Rest } from '@abp/ng.core';
import { Injectable } from '@angular/core';

@Injectable({
  providedIn: 'root',
})
export class PlanningService {
  apiName = 'Default';

  getLookahead = (input: GetLookaheadInput, config?: Partial<Rest.Config>) =>
    this.restService.request<any, LookaheadDto>({
      method: 'GET',
      url: '/api/app/planning/lookahead',
      params: { from: input.from, days: input.days },
    },
    { apiName: this.apiName, ...config });

  getCapacity = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, CapacitySettingsDto>({
      method: 'GET',
      url: '/api/app/planning/capacity',
    },
    { apiName: this.apiName, ...config });

  constructor(private restService: RestService) {}
}
