
export interface CreateOrEditNomenclatureDistrictDto {
  id?: string;
  cod: number;
  denumire?: string;
  auto?: string;
  ordine: number;
}

export interface GetNomenclatureDistrictForEditOutput {
  nomenclatureDistrict: CreateOrEditNomenclatureDistrictDto;
}

export interface GetNomenclatureDistrictForViewDto {
  nomenclatureDistrict: NomenclatureDistrictDto;
}

export interface NomenclatureDistrictDto {
  id?: string;
  cod: number;
  denumire?: string;
  auto?: string;
  ordine: number;
}
