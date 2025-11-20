import type { AuditedEntityDto } from '@abp/ng.core';

export interface CreateOrEditProductBillOfMaterialsDto {
  id?: string;
  toProduceId?: string;
  toConsumeId?: string;
  qtty: number;
  code?: string;
  description?: string;
  class?: string;
}

export interface CreateOrEditProductDto {
  id?: string;
  name?: string;
  code?: string;
  description?: string;
  class?: string;
  isActive: boolean;
  itemTypeId?: string;
  measuringUnitId?: string;
  productBillOfMaterials: CreateOrEditProductBillOfMaterialsDto[];
}

export interface GetProductForEditOutput {
  product: CreateOrEditProductDto;
  itemTypeName?: string;
  measuringUnitName?: string;
}

export interface GetProductForViewDto {
  product: ProductDto;
  itemTypeName?: string;
  measuringUnitName?: string;
}

export interface ProductBillOfMaterialsDto extends AuditedEntityDto<string> {
  toProduceId?: string;
  toConsumeId?: string;
  qtty: number;
  code?: string;
  description?: string;
  class?: string;
}

export interface ProductDto {
  id?: string;
  name?: string;
  code?: string;
  description?: string;
  class?: string;
  isActive: boolean;
  itemTypeId?: string;
  measuringUnitId?: string;
  productBillOfMaterials: ProductBillOfMaterialsDto[];
}

export interface ProductLookupTableDto {
  id?: string;
  name?: string;
  code?: string;
  class?: string;
  description?: string;
}
