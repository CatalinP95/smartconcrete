
export interface CreateOrEditMentionDto {
  id?: string;
  text?: string;
  date?: string;
  stationId?: string;
}

export interface GetMentionForEditOutput {
  mention: CreateOrEditMentionDto;
  stationName?: string;
}

export interface GetMentionForViewDto {
  mention: MentionDto;
  stationName?: string;
}

export interface MentionDto {
  id?: string;
  text?: string;
  date?: string;
  stationId?: string;
}

export interface MentionStationLookupTableDto {
  id?: string;
  displayName?: string;
}
