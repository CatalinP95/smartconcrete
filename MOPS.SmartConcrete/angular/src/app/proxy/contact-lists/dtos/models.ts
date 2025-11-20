
export interface ContactListClientListLookupTableDto {
  id?: string;
  displayName?: string;
}

export interface ContactListDto {
  id?: string;
  firstName?: string;
  lastName?: string;
  position?: string;
  phone?: string;
  email?: string;
  coments?: string;
  addressId?: string;
}

export interface CreateOrEditContactListDto {
  id?: string;
  firstName?: string;
  lastName?: string;
  position?: string;
  phone?: string;
  email?: string;
  coments?: string;
  clientListId?: string;
}

export interface GetContactListForEditOutput {
  contactList: CreateOrEditContactListDto;
  clientListDisplayProperty?: string;
}

export interface GetContactListForViewDto {
  contactList: ContactListDto;
  clientListDisplayProperty?: string;
}
