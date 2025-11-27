import type { CreateOrEditDeliveryDto, DeliveryCompanyLookupTableDto, DeliveryDriverCarLookupTableDto, DeliveryOrderLookupTableDto, DeliveryProductLookupTableDto, DeliveryStationLookupTableDto, GetAllDeliveriesInput, GetAllDeliveriesStationFilter, GetDeliveryForEditOutput, GetDeliveryForViewDto } from './dtos/models';
import type { DeliveriesAppService_ResponseNoticeNumber } from './models';
import { RestService, Rest } from '@abp/ng.core';
import type { PagedResultDto } from '@abp/ng.core';
import { Injectable } from '@angular/core';
import type { OrderStatusLookupTableDto, ResponseOrderId } from '../orders/dtos/models';

@Injectable({
  providedIn: 'root',
})
export class DeliveriesService {
  apiName = 'Default';
  

  checkIfExistSeriesAvizByAvizeAndStationId = (avize: string[], StationId: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, DeliveriesAppService_ResponseNoticeNumber>({
      method: 'POST',
      url: `/api/app/deliveries/check-if-exist-series-aviz/${StationId}`,
      body: avize,
    },
    { apiName: this.apiName,...config });
  

  createOrEditByInput = (input: CreateOrEditDeliveryDto, config?: Partial<Rest.Config>) =>
    this.restService.request<any, ResponseOrderId>({
      method: 'POST',
      url: '/api/app/deliveries/or-edit',
      body: input,
    },
    { apiName: this.apiName,...config });
  

  deleteById = (Id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, void>({
      method: 'DELETE',
      url: '/api/app/deliveries',
      params: { id: Id },
    },
    { apiName: this.apiName,...config });
  

  getAllByInput = (input: GetAllDeliveriesInput, config?: Partial<Rest.Config>) =>
    this.restService.request<any, PagedResultDto<GetDeliveryForViewDto>>({
      method: 'GET',
      url: '/api/app/deliveries',
      params: { filter: input.filter, maxDateFilter: input.maxDateFilter, minDateFilter: input.minDateFilter, codeFilter: input.codeFilter, noticeExpFilter: input.noticeExpFilter, maxQttyFilter: input.maxQttyFilter, minQttyFilter: input.minQttyFilter, notice1Filter: input.notice1Filter, notice2Filter: input.notice2Filter, maxCrtNoFilter: input.maxCrtNoFilter, minCrtNoFilter: input.minCrtNoFilter, maxQttyOrderFilter: input.maxQttyOrderFilter, minQttyOrderFilter: input.minQttyOrderFilter, addressFilter: input.addressFilter, maxQttyDeliverFilter: input.maxQttyDeliverFilter, minQttyDeliverFilter: input.minQttyDeliverFilter, pumpFilter: input.pumpFilter, maxQttyReturnFilter: input.maxQttyReturnFilter, minQttyReturnFilter: input.minQttyReturnFilter, clientDisplayPropertyFilter: input.clientDisplayPropertyFilter, productProductFilter: input.productProductFilter, carLicensePlateFilter: input.carLicensePlateFilter, driverDisplayPropertyFilter: input.driverDisplayPropertyFilter, orderOrderCodeFilter: input.orderOrderCodeFilter, sorting: input.sorting, skipCount: input.skipCount, maxResultCount: input.maxResultCount },
    },
    { apiName: this.apiName,...config });
  

  getAllCombinationOfDriverCarForDeliveryTableDropdown = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, DeliveryDriverCarLookupTableDto[]>({
      method: 'GET',
      url: '/api/app/deliveries/combination-of-driver-car-for-delivery-table-dropdown',
    },
    { apiName: this.apiName,...config });
  

  getAllCompanyForTableDropdown = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, DeliveryCompanyLookupTableDto[]>({
      method: 'GET',
      url: '/api/app/deliveries/company-for-table-dropdown',
    },
    { apiName: this.apiName,...config });
  

  getAllOrderForTableDropdown = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, DeliveryOrderLookupTableDto[]>({
      method: 'GET',
      url: '/api/app/deliveries/order-for-table-dropdown',
    },
    { apiName: this.apiName,...config });
  

  getAllProductForTableDropdown = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, DeliveryProductLookupTableDto[]>({
      method: 'GET',
      url: '/api/app/deliveries/product-for-table-dropdown',
    },
    { apiName: this.apiName,...config });
  

  getAllStationForTableDropdown = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, DeliveryStationLookupTableDto[]>({
      method: 'GET',
      url: '/api/app/deliveries/station-for-table-dropdown',
    },
    { apiName: this.apiName,...config });
  

  getAllStatusForDeliveryTableDropdown = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, OrderStatusLookupTableDto[]>({
      method: 'GET',
      url: '/api/app/deliveries/status-for-delivery-table-dropdown',
    },
    { apiName: this.apiName,...config });
  

  getDeliveryForEditById = (Id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, GetDeliveryForEditOutput>({
      method: 'GET',
      url: `/api/app/deliveries/delivery-for-edit/${Id}`,
    },
    { apiName: this.apiName,...config });
  

  getDeliveryForViewById = (id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, GetDeliveryForViewDto>({
      method: 'GET',
      url: `/api/app/deliveries/${id}/delivery-for-view`,
    },
    { apiName: this.apiName,...config });
  

  getNextCodesByStationIdAndSeries = (StationId: string, Series: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, DeliveriesAppService_ResponseNoticeNumber>({
      method: 'GET',
      url: `/api/app/deliveries/next-codes/${StationId}`,
      params: { series: Series },
    },
    { apiName: this.apiName,...config });
  

  getAllDeliveriesStationFilterByInput = (input: GetAllDeliveriesStationFilter, config?: Partial<Rest.Config>) =>
    this.restService.request<any, GetDeliveryForViewDto[]>({
      method: 'GET',
      url: '/api/app/deliveries/get-all-deliveries-station-filter',
      params: { selectedStations: input.selectedStations, dateFilter: input.dateFilter },
    },
    { apiName: this.apiName,...config });

  constructor(private restService: RestService) {}
}
