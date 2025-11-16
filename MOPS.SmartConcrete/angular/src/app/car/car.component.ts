import {
  FormGroup,
  FormBuilder,
  Validators,
  FormsModule,
  ReactiveFormsModule
} from '@angular/forms';
import { Component, inject, OnInit } from '@angular/core';
import { DatePipe, CurrencyPipe, formatDate } from '@angular/common';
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
import { CarDto, CarService } from '../proxy/cars';

@Component({
  selector: 'app-car',
  templateUrl: './car.component.html',
  imports: [
    FormsModule,
    ReactiveFormsModule,
    NgbDatepickerModule,
    NgxDatatableModule,
    NgbDropdownModule,
    ModalComponent,
    AutofocusDirective,
    PermissionDirective,
    ModalCloseDirective,
    LocalizationPipe,
    DatePipe,
  ],
  providers: [ListService],
})
export class CarComponent implements OnInit {
  public readonly list = inject(ListService);
  private carService = inject(CarService);
  private fb = inject(FormBuilder);
  private confirmation = inject(ConfirmationService);

  cars = [];
  selectedCar = {} as CarDto;  // declare selectedCar
  form: FormGroup;
  isModalOpen = false;

  ngOnInit() {
    this.getCars();
  }


  getCars() {
    this.carService.getList().subscribe((result: CarDto[]) => {
      this.cars = result;
    });
  }

  createCar() {
    this.selectedCar = {} as CarDto;
    this.buildForm();
    this.isModalOpen = true;
  }

  editCar(id: string) {
    this.carService.get(id).subscribe(car => {
      this.selectedCar = car;
      console.log(this.selectedCar);
      this.buildForm();
      this.isModalOpen = true;
    });
  }

  delete(id: string) {
    this.confirmation.warn('::AreYouSureToDelete', '::AreYouSure').subscribe(status => {
      if (status === Confirmation.Status.confirm) {
        this.carService.delete(id).subscribe(() => this.getCars());
      }
    });
  }

  buildForm() {
    this.form = this.fb.group({
      licensePlate: [this.selectedCar.licensePlate || '', Validators.required],
      model: [this.selectedCar.model || null, Validators.required],
      year: [this.selectedCar.year, Validators.required],
      vin: [this.selectedCar.vin, Validators.required],
      km: [this.selectedCar.km, Validators.required],
      isActive: [this.selectedCar.isActive],
      insurance: [
        this.selectedCar.insurance ? this.parseDate(this.selectedCar.insurance) : null,
        Validators.required,
      ],
      itp: [
        this.selectedCar.itp ? this.parseDate(this.selectedCar.itp) : null,
        Validators.required,
      ],
      vignette: [
        this.selectedCar.vignette ? this.parseDate(this.selectedCar.vignette) : null,
        Validators.required,
      ],
    });
  }

  save() {
    if (this.form.invalid) {
      return;
    }

    const formValue = this.form.value;
    const requestData = {
      ...formValue,
      insurance: this.formatDate(formValue.insurance),
      itp: this.formatDate(formValue.itp),
      vignette: this.formatDate(formValue.vignette),
    };

    let request = this.carService.create(requestData);
    if (this.selectedCar.id) {
      request = this.carService.update(this.selectedCar.id, requestData);
    }

    request.subscribe(() => {
      this.isModalOpen = false;
      this.form.reset();
      this.getCars();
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