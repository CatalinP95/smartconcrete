
export interface CreateOrEditDepartmentDto {
  id?: string;
  departamentName?: string;
}

export interface DepartmentDto {
  id?: string;
  departamentName?: string;
}

export interface GetDepartmentForEditOutput {
  department: CreateOrEditDepartmentDto;
}

export interface GetDepartmentForViewDto {
  department: DepartmentDto;
}
