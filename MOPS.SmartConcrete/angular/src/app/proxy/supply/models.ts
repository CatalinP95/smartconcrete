import type { TraceStepDto } from '../mailbox/models';

export interface MaterialStockDto {
  id: string;
  productId: string;
  code: string;
  name: string;
  unit: string;
  quantity: number;
  reorderPoint: number;
  minOrderQty: number;
  autoOrderMaxQty: number;
  leadTimeDays: number;
  supplierName?: string;
  supplierEmail?: string;
  lastDeliveryAt?: string;
  // Din ultima proiecție a agentului de aprovizionare.
  coveredUntil?: string;
  shortageDate?: string;
  demandInHorizon?: number;
  pendingOrders: number;
}

export interface UpdateMaterialStockInput {
  quantity: number;
  reorderPoint: number;
  minOrderQty: number;
  autoOrderMaxQty: number;
  leadTimeDays: number;
  supplierName?: string;
  supplierEmail?: string;
}

export interface SupplyOrderDto {
  id: string;
  materialStockId: string;
  materialCode: string;
  materialName: string;
  unit: string;
  quantity: number;
  neededBy: string;
  orderBy: string;
  supplierName?: string;
  supplierEmail?: string;
  // Propusa | Trimisa | Confirmata | Intarziata | Respinsa | Livrata
  state: string;
  reason?: string;
  affectedOrders: string[];
  decision?: string;
  decisionReasons: string[];
  sentBy?: string;
  mode?: string;
  messageSubject?: string;
  messageBody?: string;
  outboundMessageId?: string;
  sentAt?: string;
  replyMessageId?: string;
  supplierOutcome?: string;
  confirmedDate?: string;
  confirmedQty?: number;
  supplierNote?: string;
  deliveredAt?: string;
  creationTime: string;
}

export interface GetSupplyOrdersInput {
  stateFilter?: string;
  maxResultCount?: number;
}

export interface ProjectionDayDto {
  date: string;
  stockStart: number;
  demand: number;
  incoming: number;
  stockEnd: number;
}

export interface MaterialProjectionDto {
  materialCode: string;
  materialName: string;
  unit: string;
  days: ProjectionDayDto[];
  shortageDate?: string;
  coveredUntil?: string;
}

export interface SupplyStatusDto {
  workerEnabled: boolean;
  pollSeconds: number;
  autonomy: boolean;
  horizonDays: number;
  lastRunAt?: string;
  lastTrigger?: string;
  lastError?: string;
  mode?: string;
  fallbackReason?: string;
  lastCreated: number;
  lastAutoSent: number;
  projections: MaterialProjectionDto[];
  trace: TraceStepDto[];
  counts: Record<string, number>;
}
