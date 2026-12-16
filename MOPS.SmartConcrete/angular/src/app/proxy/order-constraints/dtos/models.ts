
export interface OrderConstraintDto {
  id?: string;
  orderId?: string;
  orderCode?: string;
  clientName?: string;
  orderDate?: string;
  orderTime?: string;
  orderVolume?: number;
  type?: string;
  state?: string;
  description?: string;
  sourceMessage?: string;
  receivedAt?: string;
  proposedDate?: string;
  proposedTime?: string;
  proposedVolume?: number;
  evidence?: string;
  resolvesConstraintId?: string;
  lastResponsibleMoment?: string;
  warnings: string[];
  mode?: string;
  creationTime?: string;
}

export interface GetAllOrderConstraintsInput {
  stateFilter?: string;
}

export interface AnalyzeMessageInput {
  message?: string;
  receivedAt?: string;
  mode?: string;
}

export interface AnalyzeMessageOutput {
  success: boolean;
  error?: string;
  proposals: OrderConstraintDto[];
  replyDraft?: string;
  llmCalls: number;
  inputTokens: number;
  outputTokens: number;
  latencyMs: number;
}
