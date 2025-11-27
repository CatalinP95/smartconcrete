
export interface CreateOrEditStatusTypeDto {
  id?: string;
  name?: string;
  code?: string;
}

export interface GetStatusTypeForEditOutput {
  statusType: CreateOrEditStatusTypeDto;
}

export interface GetStatusTypeForViewDto {
  statusType: StatusTypeDto;
}

export interface StatusTypeDto {
  id?: string;
  name?: string;
  code?: string;
}
