import type { CreateOrEditOrderDto, GetAllOrdersInput, GetOrderForEditOutput, OrderCompanyAddressLookupTableDto, OrderElementLookupTableDto, OrderProductLookupTableDto, OrderStatusLookupTableDto, ResponseOrderId } from './dtos/models';
import type { GetPredictionNextWeek, OrdersAppService_ResponseOrderNo, PredictionByItem, WeeklyProductConsumption } from './models';
import { RestService, Rest } from '@abp/ng.core';
import { Injectable } from '@angular/core';
import type { ClientListDto } from '../client-lists/dtos/models';
import type { ContactListDto } from '../contact-lists/dtos/models';
import type { MentionDto } from '../mentions/dtos/models';
import type { GetOrderXStationForEditOutput, ResponseOrder } from '../order-xstations/dtos/models';

@Injectable({
  providedIn: 'root',
})
export class OrdersService {
  apiName = 'Default';
  

  createOrEditByInput = (input: CreateOrEditOrderDto, config?: Partial<Rest.Config>) =>
    this.restService.request<any, ResponseOrderId>({
      method: 'POST',
      url: '/api/app/orders/or-edit',
      body: input,
    },
    { apiName: this.apiName,...config });
  

  deleteById = (Id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, void>({
      method: 'DELETE',
      url: '/api/app/orders',
      params: { id: Id },
    },
    { apiName: this.apiName,...config });
  

  getAllByInput = (input: GetAllOrdersInput, config?: Partial<Rest.Config>) =>
    this.restService.request<any, ResponseOrder>({
      method: 'GET',
      url: '/api/app/orders',
      params: { clientIdFitter: input.clientIdFitter, dateFilter: input.dateFilter, selectedStatuses: input.selectedStatuses },
    },
    { apiName: this.apiName,...config });
  

  getAllCompanyAddressForTableDropdown = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, OrderCompanyAddressLookupTableDto[]>({
      method: 'GET',
      url: '/api/app/orders/company-address-for-table-dropdown',
    },
    { apiName: this.apiName,...config });
  

  getAllCompanyAddressForTableDropdownFiltredByCompanyIdByCompanyId = (CompanyId: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, OrderCompanyAddressLookupTableDto[]>({
      method: 'GET',
      url: `/api/app/orders/company-address-for-table-dropdown-filtred-by-company-id/${CompanyId}`,
    },
    { apiName: this.apiName,...config });
  

  getAllCompanyForTableDropdown = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, ClientListDto[]>({
      method: 'GET',
      url: '/api/app/orders/company-for-table-dropdown',
    },
    { apiName: this.apiName,...config });
  

  getAllContactPersonDropdownFiltredByCompanyIdByAddressId = (AddressId: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, ContactListDto[]>({
      method: 'GET',
      url: `/api/app/orders/contact-person-dropdown-filtred-by-company-id/${AddressId}`,
    },
    { apiName: this.apiName,...config });
  

  getAllElementForTableDropdownByProductId = (productId: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, OrderElementLookupTableDto[]>({
      method: 'GET',
      url: `/api/app/orders/element-for-table-dropdown/${productId}`,
    },
    { apiName: this.apiName,...config });
  

  getAllProductForTableDropdown = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, OrderProductLookupTableDto[]>({
      method: 'GET',
      url: '/api/app/orders/product-for-table-dropdown',
    },
    { apiName: this.apiName,...config });
  

  getAllProductForTableDropdownFiltredByCompanyIdByAddressId = (AddressId: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, OrderProductLookupTableDto[]>({
      method: 'GET',
      url: `/api/app/orders/product-for-table-dropdown-filtred-by-company-id/${AddressId}`,
    },
    { apiName: this.apiName,...config });
  

  getAllStatusForTableDropdown = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, OrderStatusLookupTableDto[]>({
      method: 'GET',
      url: '/api/app/orders/status-for-table-dropdown',
    },
    { apiName: this.apiName,...config });
  

  getConsumtionLastWeek = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, PredictionByItem[]>({
      method: 'GET',
      url: '/api/app/orders/consumtion-last-week',
    },
    { apiName: this.apiName,...config });
  

  getMentionByStationByStationId = (stationId: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, MentionDto[]>({
      method: 'GET',
      url: `/api/app/orders/mention-by-station/${stationId}`,
    },
    { apiName: this.apiName,...config });
  

  getNextOrderNo = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, OrdersAppService_ResponseOrderNo>({
      method: 'GET',
      url: '/api/app/orders/next-order-no',
    },
    { apiName: this.apiName,...config });
  

  getOrderForEditByInput = (input: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, GetOrderForEditOutput>({
      method: 'GET',
      url: '/api/app/orders/order-for-edit',
      params: { input },
    },
    { apiName: this.apiName,...config });
  

  getOrderForViewById = (Id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, GetOrderForEditOutput>({
      method: 'GET',
      url: `/api/app/orders/order-for-view/${Id}`,
    },
    { apiName: this.apiName,...config });
  

  getPredictionForNextWeek = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, GetPredictionNextWeek>({
      method: 'GET',
      url: '/api/app/orders/prediction-for-next-week',
    },
    { apiName: this.apiName,...config });
  

  getStationForNewOrder = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, GetOrderXStationForEditOutput[]>({
      method: 'GET',
      url: '/api/app/orders/station-for-new-order',
    },
    { apiName: this.apiName,...config });
  

  getWeeklyProductConsumption = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, WeeklyProductConsumption[]>({
      method: 'GET',
      url: '/api/app/orders/weekly-product-consumption',
    },
    { apiName: this.apiName,...config });
  

  predictionNextWeekByInput = (input: GetPredictionNextWeek, config?: Partial<Rest.Config>) =>
    this.restService.request<any, void>({
      method: 'POST',
      url: '/api/app/orders/prediction-next-week',
      body: input,
    },
    { apiName: this.apiName,...config });
  

  pythonPredictionNextWeekByInput = (input: GetPredictionNextWeek, config?: Partial<Rest.Config>) =>
    this.restService.request<any, void>({
      method: 'POST',
      url: '/api/app/orders/python-prediction-next-week',
      body: input,
    },
    { apiName: this.apiName,...config });

  constructor(private restService: RestService) {}
}
