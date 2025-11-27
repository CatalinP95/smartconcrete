
export interface CreateOrEditSerieDto {
  id?: string;
  code?: string;
  from?: string;
  to?: string;
  stationId?: string;
}

export interface GetSerieForEditOutput {
  serie: CreateOrEditSerieDto;
  stationName?: string;
}

export interface GetSerieForViewDto {
  serie: SerieDto;
  stationName?: string;
}

export interface SerieDto {
  id?: string;
  code?: string;
  from?: string;
  to?: string;
  stationId?: string;
}

export interface SerieStationLookupTableDto {
  id?: string;
  displayName?: string;
}
