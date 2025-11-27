
export interface CreateOrEditStatusDto {
  id?: string;
  name?: string;
  color?: string;
  code?: string;
  statusTypeId?: string;
}

export interface GetStatusForEditOutput {
  status: CreateOrEditStatusDto;
  statusTypeName?: string;
}

export interface GetStatusForViewDto {
  status: StatusDto;
  statusTypeName?: string;
}

export interface StatusDto {
  id?: string;
  name?: string;
  color?: string;
  code?: string;
  statusTypeId?: string;
}

export interface StatusStatusTypeLookupTableDto {
  id?: string;
  displayName?: string;
}
