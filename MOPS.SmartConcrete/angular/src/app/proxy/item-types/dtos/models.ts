
export interface CreateOrEditItemTypeDto {
  id?: string;
  code?: string;
  name?: string;
}

export interface GetItemTypeForEditOutput {
  itemType: CreateOrEditItemTypeDto;
}

export interface GetItemTypeForViewDto {
  itemType: ItemTypeDto;
}

export interface ItemTypeDto {
  id?: string;
  code?: string;
  name?: string;
}
