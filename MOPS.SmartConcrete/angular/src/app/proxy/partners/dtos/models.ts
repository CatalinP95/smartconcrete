
export interface CreateOrEditPartnerDto {
  id?: string;
  name?: string;
}

export interface GetPartnerForEditOutput {
  partner: CreateOrEditPartnerDto;
}

export interface GetPartnerForViewDto {
  partner: PartnerDto;
}

export interface PartnerDto {
  id?: string;
  name?: string;
}
