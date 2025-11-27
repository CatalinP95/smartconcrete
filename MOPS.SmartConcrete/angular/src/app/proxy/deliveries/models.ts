import type { Error } from '../client-lists/dtos/models';

export interface DeliveriesAppService_ResponseNoticeNumber {
  success: boolean;
  error: Error;
  notice1?: string;
  notice2?: string;
}
