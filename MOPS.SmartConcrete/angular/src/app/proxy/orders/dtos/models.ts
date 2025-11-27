import type { GetDeliveryForEditOutput } from '../../deliveries/dtos/models';
import type { GetOrderXStationForEditOutput } from '../../order-xstations/dtos/models';
import type { Error } from '../../client-lists/dtos/models';

export interface CreateOrEditOrderDto {
  id?: string;
  date?: string;
  time?: string;
  orderCode?: string;
  requestVolume: number;
  deliveredVolume: number;
  pump?: string;
  elementId?: string;
  phone?: string;
  contactPerson?: string;
  restrictions?: string;
  clientId?: string;
  addressId?: string;
  productId?: string;
  isReadOnly?: boolean;
  statusId?: string;
  obs?: string;
  isExported?: boolean;
  createOrEditDeliveryDtos: GetDeliveryForEditOutput[];
  orderXStation: GetOrderXStationForEditOutput[];
}

export interface GetAllOrdersInput {
  clientIdFitter?: string;
  dateFilter?: string;
  selectedStatuses: string[];
}

export interface GetOrderForEditOutput {
  order: CreateOrEditOrderDto;
  clientName?: string;
  addressDisplayProperty?: string;
  product?: string;
  elementDisplayProperty?: string;
  status?: string;
  statusColor?: string;
  statusCode?: string;
  isPlan: boolean;
  isInExec: boolean;
  isInEdit: boolean;
  isReadOnly: boolean;
  orderXStations: GetOrderXStationForEditOutput[];
}

export interface OrderCompanyAddressLookupTableDto {
  id?: string;
  displayName?: string;
}

export interface OrderElementLookupTableDto {
  id?: string;
  displayName?: string;
}

export interface OrderProductLookupTableDto {
  id?: string;
  displayName?: string;
}

export interface OrderStatusLookupTableDto {
  id?: string;
  displayName?: string;
  color?: string;
}

export interface ResponseOrderId {
  success: boolean;
  error: Error;
  orderId?: string;
}
