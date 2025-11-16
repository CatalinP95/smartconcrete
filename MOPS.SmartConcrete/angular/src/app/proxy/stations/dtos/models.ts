
export interface CreateOrEditStationDto {
  id?: string;
  name?: string;
  address?: string;
  code?: string;
}

export interface GetStationForEditOutput {
  station: CreateOrEditStationDto;
}

export interface GetStationForViewDto {
  station: StationDto;
}

export interface StationDto {
  id?: string;
  name?: string;
  address?: string;
  code?: string;
}
