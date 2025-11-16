
export interface CreateOrEditPositionDto {
  id?: string;
  name?: string;
}

export interface GetPositionForEditOutput {
  position: CreateOrEditPositionDto;
}

export interface GetPositionForViewDto {
  position: PositionDto;
}

export interface PositionDto {
  id?: string;
  name?: string;
}
