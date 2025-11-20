
export interface CreateOrEditNomenclatureCityDto {
  id?: string;
  cod: number;
  cod_POLITIE: number;
  denumire?: string;
  tpl_cod?: string;
  cod_postal: number;
  sar_cod?: string;
  loc_jud_cod: number;
  loc_cod: number;
  are_primarie?: string;
  cod_fiscal_primarie: number;
  cod_politie_tata: number;
  sar_cod_mf?: string;
  cod_siruta: number;
  cod_siruta_tata: number;
  jud_cod: number;
}

export interface GetNomenclatureCityForEditOutput {
  nomenclatureCity: CreateOrEditNomenclatureCityDto;
}

export interface GetNomenclatureCityForViewDto {
  nomenclatureCity: NomenclatureCityDto;
}

export interface NomenclatureCityDto {
  id?: string;
  cod: number;
  jud_cod: number;
  cod_POLITIE?: number;
  denumire?: string;
  tpl_cod?: string;
  cod_postal?: number;
  sar_cod?: string;
  loc_jud_cod?: number;
  loc_cod?: number;
  are_primarie?: string;
  cod_fiscal_primarie?: number;
  cod_politie_tata?: number;
  sar_cod_mf?: string;
  cod_siruta?: number;
  cod_siruta_tata?: number;
}
