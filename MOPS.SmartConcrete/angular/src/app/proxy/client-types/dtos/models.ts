
export interface ClientTypeDto {
  id?: string;
  tipClient?: string;
}

export interface CreateOrEditClientTypeDto {
  id?: string;
  tipClient?: string;
}

export interface GetClientTypeForEditOutput {
  clientType: CreateOrEditClientTypeDto;
}

export interface GetClientTypeForViewDto {
  clientType: ClientTypeDto;
}
