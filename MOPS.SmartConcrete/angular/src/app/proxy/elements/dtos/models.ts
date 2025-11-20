
export interface CreateOrEditElementDto {
  id?: string;
  name?: string;
  isActive: boolean;
}

export interface ElementDto {
  id?: string;
  name?: string;
  isActive: boolean;
}

export interface GetElementForEditOutput {
  element: CreateOrEditElementDto;
}

export interface GetElementForViewDto {
  element: ElementDto;
}
