import type { ClientAttachDto } from '../../client-attachs/dtos/models';
import type { AddressDto } from '../../addresses/dtos/models';
import type { NomenclatureCityDto } from '../../nomenclature-cities/dtos/models';

export interface ClientListDto {
  id?: string;
  numeClient?: string;
  lastName?: string;
  firstName?: string;
  e_Mail?: string;
  telefon?: string;
  codFiscal_CI?: string;
  nrInreg_CNP?: string;
  codCharisma?: string;
  obsModifyByContract?: string;
  scpTVA?: boolean;
  destinatieClientId: number;
  reverificat: number;
  partnerId?: string;
}

export interface ClientListPartnerLookupTableDto {
  id?: string;
  displayName?: string;
}

export interface CreateOrEditClientListDto {
  id?: string;
  numeClient?: string;
  lastName?: string;
  firstName?: string;
  e_Mail?: string;
  telefon?: string;
  codFiscal_CI?: string;
  nrInreg_CNP?: string;
  partnerId?: string;
  obsModifyByContract?: string;
  scpTVA?: boolean;
  clientAttachList: ClientAttachDto[];
  addresses: AddressDto[];
  lastModifierId?: string;
  lastModificationTime?: string;
  creatorId?: string;
}

export interface Error {
  code?: string;
  message?: string;
  details?: string;
}

export interface GetClientListForEditOutput {
  clientList: CreateOrEditClientListDto;
  partnerName?: string;
  clientAttachList: ClientAttachDto[];
  assignedCities: NomenclatureCityDto[];
}

export interface GetClientListForViewDto {
  clientList: ClientListDto;
  partnerName?: string;
  createUser?: string;
  creationTime?: string;
  modifyUser?: string;
  modifyTime?: string;
}

export interface Response {
  success: boolean;
  error: Error;
  clientModify: GetClientListForViewDto;
}
