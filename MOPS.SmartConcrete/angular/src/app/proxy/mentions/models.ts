import type { Error } from '../client-lists/dtos/models';

export interface ResponseCheck {
  success: boolean;
  error: Error;
}
