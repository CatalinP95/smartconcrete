import type { ProductDto } from '../../products/dtos/models';

export interface CreateOrEditElementXProductDto {
  id?: string;
  elementId?: string;
  productId?: string;
}

export interface ElementXProductDto {
  id?: string;
  elementId?: string;
  productId?: string;
  product: ProductDto;
}
