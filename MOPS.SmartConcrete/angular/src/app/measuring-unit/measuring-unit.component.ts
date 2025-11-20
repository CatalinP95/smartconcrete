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
import { MeasuringUnitsService } from '../proxy/measuring-units';
import { CreateOrEditMeasuringUnitDto, GetMeasuringUnitForEditOutput, GetMeasuringUnitForViewDto, MeasuringUnitDto } from '../proxy/measuring-units/dtos';


@Component({
  selector: 'app-measuringUnit',
  templateUrl: './measuring-unit.component.html',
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
  ],
  providers: [ListService],
})
export class MeasuringUnitComponent implements OnInit {
  public readonly list = inject(ListService);
  private measuringUnitService = inject(MeasuringUnitsService);
  private fb = inject(FormBuilder);
  private confirmation = inject(ConfirmationService);

  measuringUnits = [];
  selectedMeasuringUnit = {} as GetMeasuringUnitForEditOutput;  // declare selectedMeasuringUnit
  form: FormGroup;
  isModalOpen = false;

  ngOnInit() {
    this.getMeasuringUnits();
  }


  getMeasuringUnits() {
    this.measuringUnitService.getAll().subscribe((result) => {
      this.measuringUnits = result.items;
      console.log(this.measuringUnits);
    });
  }

  createMeasuringUnit() {
    this.selectedMeasuringUnit = {} as GetMeasuringUnitForEditOutput;
    this.selectedMeasuringUnit.measuringUnit = {} as CreateOrEditMeasuringUnitDto;
    this.buildForm();
    this.isModalOpen = true;
  }

  editMeasuringUnit(id) {
    this.measuringUnitService.getMeasuringUnitForEditById(id).subscribe(measuringUnit => {
      this.selectedMeasuringUnit = measuringUnit;
      console.log(this.selectedMeasuringUnit);
      this.buildForm();
      this.isModalOpen = true;
    });
  }

  delete(id) {
    console.log(id)
    this.confirmation.warn('::AreYouSureToDelete', '::AreYouSure').subscribe(status => {
      if (status === Confirmation.Status.confirm) {
        this.measuringUnitService.delete(id).subscribe(() => this.getMeasuringUnits());
      }
    });
  }

  buildForm() {
    this.form = this.fb.group({
      name: [this.selectedMeasuringUnit.measuringUnit.name || '', Validators.required],
      code: [this.selectedMeasuringUnit.measuringUnit.code || '', Validators.required],
    });
  }

  save() {
    if (this.form.invalid) {
      return;
    }

    const formValue = this.form.value;
    const requestData = {
      ...formValue,
      id:this.selectedMeasuringUnit.measuringUnit.id
    };

    console.log(requestData)
    let request = this.measuringUnitService.createOrEditByInput(requestData);


    request.subscribe(() => {
      this.isModalOpen = false;
      this.form.reset();
      this.getMeasuringUnits();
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