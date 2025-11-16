import {
  FormGroup,
  FormBuilder,
  Validators,
  FormsModule,
  ReactiveFormsModule
} from '@angular/forms';
import { Component, inject, OnInit } from '@angular/core';
import { DatePipe, CurrencyPipe, formatDate, CommonModule } from '@angular/common';
import { NgbDatepickerModule, NgbDateStruct, NgbDropdownModule } from '@ng-bootstrap/ng-bootstrap';
import { NgxDatatableModule } from '@swimlane/ngx-datatable';
import {
  ListService,
  PagedResultDto,
  LocalizationPipe,
  PermissionDirective,
  AutofocusDirective
} from '@abp/ng.core';
import {
  ConfirmationService,
  Confirmation,
  NgxDatatableDefaultDirective,
  NgxDatatableListDirective,
  ModalCloseDirective,
  ModalComponent
} from '@abp/ng.theme.shared';
import { DriversService } from '../proxy/drivers';
import { CreateOrEditDriverDto, GetDriverForEditOutput, GetDriverForViewDto, DriverDto } from '../proxy/drivers/dtos';


@Component({
  selector: 'app-driver',
  templateUrl: './driver.component.html',
  imports: [
    FormsModule,
    CommonModule,
    ReactiveFormsModule,
    NgbDatepickerModule,
    NgxDatatableModule,
    NgbDropdownModule,
    ModalComponent,
    AutofocusDirective,
    PermissionDirective,
    ModalCloseDirective,
    LocalizationPipe,
  ],
  providers: [ListService],
})
export class DriverComponent implements OnInit {
  public readonly list = inject(ListService);
  private driverService = inject(DriversService);
  private fb = inject(FormBuilder);
  private confirmation = inject(ConfirmationService);

  drivers = [];
  positions = [];
  cars = [];
  selectedDriver = {} as GetDriverForEditOutput;  // declare selectedDriver
  form: FormGroup;
  isModalOpen = false;

  ngOnInit() {
    this.getDrivers();
  }


  getDrivers() {
    this.driverService.getAll().subscribe((result) => {
      this.drivers = result.items;
      console.log(this.drivers);
    });
  }


  getCars() {
    this.driverService.getAllCarForTableDropdown().subscribe((result) => {
      this.cars = result;
      console.log(this.cars);
    });
  }


  getPositions() {
    this.driverService.getAllPositionForTableDropdown().subscribe((result) => {
      this.positions = result;
      console.log(this.positions);
    });
  }

  createDriver() {
    this.selectedDriver = {} as GetDriverForEditOutput;
    this.selectedDriver.driver = {} as CreateOrEditDriverDto;
    this.buildForm();
    this.getCars();
    this.getPositions();
    this.isModalOpen = true;
  }

  editDriver(id) {
    this.driverService.getDriverForEditById(id).subscribe(driver => {
      this.selectedDriver = driver;
      console.log(this.selectedDriver);
      this.buildForm();
      this.getCars();
      this.getPositions();
      this.isModalOpen = true;
    });
  }

  delete(id) {
    console.log(id)
    this.confirmation.warn('::AreYouSureToDelete', '::AreYouSure').subscribe(status => {
      if (status === Confirmation.Status.confirm) {
        this.driverService.delete(id).subscribe(() => this.getDrivers());
      }
    });
  }

  buildForm() {
    this.form = this.fb.group({
      firstName: [this.selectedDriver.driver.firstName || '', Validators.required],
      lastName: [this.selectedDriver.driver.lastName || '', Validators.required],
      licenseNumber: [this.selectedDriver.driver.licenseNumber || '', Validators.required],
      phoneNumber: [this.selectedDriver.driver.phoneNumber || '', Validators.required],
      email: [this.selectedDriver.driver.email || '', Validators.required],
      isActive: [this.selectedDriver.driver.isActive],
      hireDate: [
        this.selectedDriver.driver.hireDate ? this.parseDate(this.selectedDriver.driver.hireDate) : null,
        Validators.required,
      ],
      positionId: [this.selectedDriver.driver.positionId ?? null, Validators.required],
      carId: [this.selectedDriver.driver.carId ?? null, Validators.required],
    });
  }

  save() {
    if (this.form.invalid) {
      return;
    }

    const formValue = this.form.value;
    const requestData = {
      ...formValue,
      id: this.selectedDriver.driver.id,
      hireDate: this.formatDate(formValue.hireDate),
    };

    console.log(requestData)
    let request = this.driverService.createOrEditByInput(requestData);


    request.subscribe(() => {
      this.isModalOpen = false;
      this.form.reset();
      this.getDrivers();
    });
  }

  private parseDate(value: string | Date): NgbDateStruct | null {
    if (!value) {
      return null;
    }

    const date = new Date(value);
    if (isNaN(date.getTime())) {
      return null;
    }

    return {
      year: date.getFullYear(),
      month: date.getMonth() + 1,
      day: date.getDate(),
    };
  }

  private formatDate(dateStruct: NgbDateStruct | null): string {
    if (!dateStruct) {
      return '';
    }

    const date = new Date(dateStruct.year, dateStruct.month - 1, dateStruct.day);
    return formatDate(date, 'yyyy-MM-dd', 'en');
  }
}