import type {
  GetInboundInput,
  InboundMessageDetailDto,
  InboundMessageDto,
  MailboxStatusDto,
  OutboundMessageDto,
  SimulateScenarioInput,
} from './models';
import { RestService, Rest } from '@abp/ng.core';
import { Injectable } from '@angular/core';

@Injectable({
  providedIn: 'root',
})
export class MailboxService {
  apiName = 'Default';

  getInbound = (input: GetInboundInput, config?: Partial<Rest.Config>) =>
    this.restService.request<any, InboundMessageDto[]>({
      method: 'GET',
      url: '/api/app/mailbox/inbound',
      params: { stateFilter: input.stateFilter, maxResultCount: input.maxResultCount },
    },
    { apiName: this.apiName, ...config });

  get = (id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, InboundMessageDetailDto>({
      method: 'GET',
      url: `/api/app/mailbox/${id}`,
    },
    { apiName: this.apiName, ...config });

  getOutbound = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, OutboundMessageDto[]>({
      method: 'GET',
      url: '/api/app/mailbox/outbound',
    },
    { apiName: this.apiName, ...config });

  getStatus = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, MailboxStatusDto>({
      method: 'GET',
      url: '/api/app/mailbox/status',
    },
    { apiName: this.apiName, ...config });

  simulate = (input: SimulateScenarioInput, config?: Partial<Rest.Config>) =>
    this.restService.request<any, InboundMessageDto>({
      method: 'POST',
      url: '/api/app/mailbox/simulate',
      body: input,
    },
    { apiName: this.apiName, ...config });

  reprocess = (id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, InboundMessageDto>({
      method: 'POST',
      url: `/api/app/mailbox/${id}/reprocess`,
    },
    { apiName: this.apiName, ...config });

  constructor(private restService: RestService) {}
}
