
export interface CreateOrEditMeasuringUnitDto {
  id?: string;
  code?: string;
  name?: string;
}

export interface GetMeasuringUnitForEditOutput {
  measuringUnit: CreateOrEditMeasuringUnitDto;
}

export interface GetMeasuringUnitForViewDto {
  measuringUnit: MeasuringUnitDto;
}

export interface MeasuringUnitDto {
  id?: string;
  code?: string;
  name?: string;
}
