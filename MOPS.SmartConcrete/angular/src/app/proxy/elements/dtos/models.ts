import type { CreateOrEditElementXProductDto, ElementXProductDto } from '../../element-xproduct/dtos/models';

export interface CreateOrEditElementDto {
  id?: string;
  name?: string;
  isActive: boolean;
  createOrEditElementXProductDtos: CreateOrEditElementXProductDto[];
}

export interface ElementDto {
  id?: string;
  name?: string;
  isActive: boolean;
  elementXProducts: ElementXProductDto[];
}

export interface GetElementForEditOutput {
  element: CreateOrEditElementDto;
}

export interface GetElementForViewDto {
  element: ElementDto;
}
