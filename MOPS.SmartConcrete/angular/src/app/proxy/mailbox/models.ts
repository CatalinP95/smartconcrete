import type { OrderConstraintDto } from '../order-constraints/dtos/models';

export interface TraceStepDto {
  agent: string;
  title: string;
  detail: string;
  llmCalls: number;
  durationMs: number;
}

export interface InboundMessageDto {
  id: string;
  channel: string;
  fromAddress?: string;
  fromName?: string;
  toAddress?: string;
  subject?: string;
  body: string;
  receivedAt: string;
  state: string;
  attempts: number;
  processedAt?: string;
  error?: string;
  clientId?: string;
  clientName?: string;
  senderResolution?: string;
  mode?: string;
  fallbackReason?: string;
  llmCalls: number;
  inputTokens: number;
  outputTokens: number;
  latencyMs: number;
  proposalsCount: number;
  autoAppliedCount: number;
  escalatedCount: number;
  negotiatedCount: number;
  summary?: string;
  replyId?: string;
  creationTime: string;
  // client | furnizor
  kind: string;
}

export interface OutboundMessageDto {
  id: string;
  inReplyToId?: string;
  kind: string;
  toAddress?: string;
  toName?: string;
  subject: string;
  body: string;
  state: string;
  sentAt: string;
  error?: string;
}

export interface InboundMessageDetailDto extends InboundMessageDto {
  trace: TraceStepDto[];
  constraints: OrderConstraintDto[];
  reply?: OutboundMessageDto;
}

export interface GetInboundInput {
  stateFilter?: string;
  maxResultCount?: number;
}

export interface SimulateScenarioInput {
  scenario: string;
}

export interface ScenarioInfoDto {
  key: string;
  title: string;
  description: string;
  expected: string;
}

export interface MailboxStatusDto {
  workerEnabled: boolean;
  autonomy: boolean;
  pollSeconds: number;
  lastRunAt?: string;
  lastProcessedAt?: string;
  lastError?: string;
  processedTotal: number;
  agentServiceUrl: string;
  agentServiceOnline: boolean;
  agentServiceModel?: string;
  agentServiceHasKey?: boolean;
  plantAddress: string;
  smtpEnabled: boolean;
  smtpTarget?: string;
  counts: Record<string, number>;
  scenarios: ScenarioInfoDto[];
}
