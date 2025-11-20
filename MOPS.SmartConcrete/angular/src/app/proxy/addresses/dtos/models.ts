import type { ContactListDto } from '../../contact-lists/dtos/models';
import type { ClientXCodeDto } from '../../client-xcodes/dtos/models';

export interface AddressClientListLookupTableDto {
  id?: string;
  displayName?: string;
}

export interface AddressDto {
  id?: string;
  country?: string;
  districtCodeId?: string;
  cityCodeId?: string;
  street?: string;
  no?: string;
  additionalInfo?: string;
  clientListId?: string;
  contactLists: ContactListDto[];
  clientXCodes: ClientXCodeDto[];
}

export interface CreateOrEditAddressDto {
  id?: string;
  country?: string;
  district?: string;
  city?: string;
  districtCode?: string;
  cityCode?: string;
  street?: string;
  no?: string;
  additionalInfo?: string;
  clientListId?: string;
  contactLists: ContactListDto[];
  clientXCodes: ClientXCodeDto[];
}

export interface GetAddressForEditOutput {
  address: CreateOrEditAddressDto;
  clientListDisplayProperty?: string;
}

export interface GetAddressForViewDto {
  address: AddressDto;
  clientListDisplayProperty?: string;
}
