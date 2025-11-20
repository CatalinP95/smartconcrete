
export interface ClientXCodeClientListLookupTableDto {
  id?: string;
  displayName?: string;
}

export interface ClientXCodeDto {
  id?: string;
  addressId?: string;
  productId?: string;
}

export interface ClientXCodeProductLookupTableDto {
  id?: string;
  displayName?: string;
}

export interface CreateOrEditClientXCodeDto {
  id?: string;
  addressId?: string;
  productId?: string;
}

export interface GetClientXCodeForEditOutput {
  clientXCode: CreateOrEditClientXCodeDto;
  address?: string;
  productDisplayProperty?: string;
}

export interface GetClientXCodeForViewDto {
  clientXCode: ClientXCodeDto;
  address?: string;
  productDisplayProperty?: string;
}
