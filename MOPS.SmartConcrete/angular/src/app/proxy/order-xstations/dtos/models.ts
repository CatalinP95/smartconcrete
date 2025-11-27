import type { Error } from '../../client-lists/dtos/models';

export interface CreateOrEditOrderXStationDto {
  id?: string;
  deliveredQtty?: number;
  qtty: number;
  orderId?: string;
  stationId?: string;
}

export interface GetOrderXStationForEditOutput {
  orderXStation: CreateOrEditOrderXStationDto;
  orderOrderCode?: string;
  stationName?: string;
}

export interface GetOrderXStationForViewDto {
  orderXStation: OrderXStationDto;
  orderOrderCode?: string;
  stationName?: string;
}

export interface OrderXStationDto {
  id?: string;
  qtty: number;
  orderId?: string;
  stationId?: string;
}

export interface OrderXStationOrderLookupTableDto {
  id?: string;
  displayName?: string;
}

export interface OrderXStationStationLookupTableDto {
  id?: string;
  displayName?: string;
}

export interface ResponseOrder {
  success: boolean;
  error: Error;
  orders: Record<string, object>;
}
