import type { Error } from '../client-lists/dtos/models';
import type { Entity } from '../volo/abp/domain/entities/models';

export interface GetPredictionNextWeek {
  predictionByItem: PredictionByItem[];
}

export interface OrdersAppService_ResponseOrderNo {
  success: boolean;
  error: Error;
  orderNo?: string;
}

export interface PredictionByItem {
  productId?: string;
  productName?: string;
  predictedConsumption: number;
}

export interface WeeklyProductConsumption extends Entity<number> {
  weekStart?: string;
  weekEnd?: string;
  productId?: string;
  productName?: string;
  totalConsumed: number;
}
