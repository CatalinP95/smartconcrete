import type { EventScenarioDto, ExternalEventDto, ReceiveEventInput, SimulateEventInput } from './models';
import { RestService, Rest } from '@abp/ng.core';
import { Injectable } from '@angular/core';

@Injectable({
  providedIn: 'root',
})
export class EventsService {
  apiName = 'Default';

  getAll = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, ExternalEventDto[]>({
      method: 'GET',
      url: '/api/app/events',
    },
    { apiName: this.apiName, ...config });

  get = (id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, ExternalEventDto>({
      method: 'GET',
      url: `/api/app/events/${id}`,
    },
    { apiName: this.apiName, ...config });

  receive = (input: ReceiveEventInput, config?: Partial<Rest.Config>) =>
    this.restService.request<any, ExternalEventDto>({
      method: 'POST',
      url: '/api/app/events/receive',
      body: input,
    },
    { apiName: this.apiName, ...config });

  simulate = (input: SimulateEventInput, config?: Partial<Rest.Config>) =>
    this.restService.request<any, ExternalEventDto>({
      method: 'POST',
      url: '/api/app/events/simulate',
      body: input,
    },
    { apiName: this.apiName, ...config });

  notify = (id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, ExternalEventDto>({
      method: 'POST',
      url: `/api/app/events/${id}/notify`,
    },
    { apiName: this.apiName, ...config });

  close = (id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, ExternalEventDto>({
      method: 'POST',
      url: `/api/app/events/${id}/close`,
    },
    { apiName: this.apiName, ...config });

  getScenarios = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, EventScenarioDto[]>({
      method: 'GET',
      url: '/api/app/events/scenarios',
    },
    { apiName: this.apiName, ...config });

  constructor(private restService: RestService) {}
}
