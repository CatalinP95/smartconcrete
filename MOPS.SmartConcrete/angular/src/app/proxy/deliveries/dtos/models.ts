import type { PagedAndSortedResultRequestDto } from '@abp/ng.core';

export interface CreateOrEditDeliveryDto {
  id?: string;
  date?: string;
  noticeExp?: string;
  qtty: number;
  qtty2: number;
  notice2?: string;
  crtNo: number;
  qttyOrder: number;
  address?: string;
  qttyDeliver: number;
  qttyReturn: number;
  clientId?: string;
  productId?: string;
  stationId?: string;
  car?: string;
  driver?: string;
  statusId?: string;
  orderId?: string;
  isReadOnly?: boolean;
}

export interface DeliveryCompanyLookupTableDto {
  id?: string;
  displayName?: string;
}

export interface DeliveryDriverCarLookupTableDto {
  key?: string;
  driver?: string;
  car?: string;
}

export interface DeliveryDto {
  id?: string;
  date?: string;
  noticeExp?: string;
  qtty: number;
  qtty2: number;
  notice2?: string;
  crtNo: number;
  qttyOrder: number;
  address?: string;
  qttyDeliver: number;
  qttyReturn: number;
  clientId?: string;
  productId?: string;
  stationId?: string;
  car?: string;
  driver?: string;
  statusId?: string;
  orderId?: string;
}

export interface DeliveryOrderLookupTableDto {
  id?: string;
  displayName?: string;
}

export interface DeliveryProductLookupTableDto {
  id?: string;
  displayName?: string;
}

export interface DeliveryStationLookupTableDto {
  id?: string;
  displayName?: string;
}

export interface GetAllDeliveriesInput extends PagedAndSortedResultRequestDto {
  filter?: string;
  maxDateFilter?: string;
  minDateFilter?: string;
  codeFilter?: string;
  noticeExpFilter?: string;
  maxQttyFilter?: number;
  minQttyFilter?: number;
  notice1Filter?: string;
  notice2Filter?: string;
  maxCrtNoFilter?: number;
  minCrtNoFilter?: number;
  maxQttyOrderFilter?: number;
  minQttyOrderFilter?: number;
  addressFilter?: string;
  maxQttyDeliverFilter?: number;
  minQttyDeliverFilter?: number;
  pumpFilter?: string;
  maxQttyReturnFilter?: number;
  minQttyReturnFilter?: number;
  clientDisplayPropertyFilter?: string;
  productProductFilter?: string;
  carLicensePlateFilter?: string;
  driverDisplayPropertyFilter?: string;
  orderOrderCodeFilter?: string;
}

export interface GetAllDeliveriesStationFilter {
  selectedStations: string[];
  dateFilter?: string;
}

export interface GetDeliveryForEditOutput {
  delivery: CreateOrEditDeliveryDto;
  clientDisplayProperty?: string;
  product?: string;
  statusDisplayProperty?: string;
  statusCodeDisplayProperty?: string;
  isReadOnly: boolean;
  orderOrderCode?: string;
  orderStation?: string;
  stationName?: string;
}

export interface GetDeliveryForViewDto {
  delivery: DeliveryDto;
  clientDisplayProperty?: string;
  product?: string;
  addressDisplayProperty?: string;
  cementClassCementClass?: string;
  statusDisplayProperty?: string;
  statusColor?: string;
  orderOrderCode?: string;
  orderStation?: string;
}
