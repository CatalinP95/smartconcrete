import type { TraceStepDto } from '../mailbox/models';
import type { OrderConstraintDto } from '../order-constraints/dtos/models';

export interface EventImpactDto {
  orderCode: string;
  client: string;
  date: string;
  time?: string;
  // ridicat | mediu | scazut
  risk: string;
  // muta | notifica | verifica
  recommendation: string;
  suggestedDate?: string;
  suggestedTime?: string;
  suggestedStation?: string;
  reason: string;
}

export interface ExternalEventDto {
  id: string;
  // vreme | trafic | statie | altul
  kind: string;
  title: string;
  description?: string;
  startsAt: string;
  endsAt: string;
  station?: string;
  severity: string;
  source?: string;
  receivedAt: string;
  // Nou | Evaluat | Notificat | Inchis | Eroare
  state: string;
  error?: string;
  mode?: string;
  fallbackReason?: string;
  affectedCount: number;
  clientNoticeDraft?: string;
  llmCalls: number;
  assessedAt?: string;
  notifiedAt?: string;
  notifiedClients: number;
  impacts: EventImpactDto[];
  trace: TraceStepDto[];
  constraints: OrderConstraintDto[];
}

export interface ReceiveEventInput {
  apiKey?: string;
  kind?: string;
  title: string;
  description?: string;
  startsAt: string;
  endsAt: string;
  station?: string;
  severity?: string;
  source?: string;
}

export interface SimulateEventInput {
  scenario: string;
}

export interface EventScenarioDto {
  key: string;
  title: string;
  description: string;
}
