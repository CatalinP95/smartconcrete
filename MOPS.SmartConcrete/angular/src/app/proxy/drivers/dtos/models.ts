
export interface CreateOrEditDriverDto {
  id?: string;
  firstName?: string;
  lastName?: string;
  licenseNumber?: string;
  phoneNumber?: string;
  email?: string;
  hireDate?: string;
  isActive: boolean;
  positionId?: string;
  carId?: string;
}

export interface DriverCarLookupTableDto {
  id?: string;
  displayName?: string;
}

export interface DriverDto {
  id?: string;
  firstName?: string;
  lastName?: string;
  licenseNumber?: string;
  phoneNumber?: string;
  email?: string;
  hireDate?: string;
  isActive: boolean;
  positionId?: string;
  carId?: string;
}

export interface DriverPositionLookupTableDto {
  id?: string;
  displayName?: string;
}

export interface GetDriverForEditOutput {
  driver: CreateOrEditDriverDto;
  positionName?: string;
  carLicensePlate?: string;
}

export interface GetDriverForViewDto {
  driver: DriverDto;
  positionName?: string;
  carLicensePlate?: string;
}
