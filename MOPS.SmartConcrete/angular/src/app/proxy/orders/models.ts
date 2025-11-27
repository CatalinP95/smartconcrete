import type { Error } from '../client-lists/dtos/models';

export interface OrdersAppService_ResponseOrderNo {
  success: boolean;
  error: Error;
  orderNo?: string;
}
