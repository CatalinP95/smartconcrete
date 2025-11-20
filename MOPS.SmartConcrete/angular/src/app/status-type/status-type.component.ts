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
import { StatusTypesService } from '../proxy/status-types';
import { GetStatusTypeForEditOutput, CreateOrEditStatusTypeDto } from '../proxy/status-types/dtos';



@Component({
  selector: 'app-statusType',
  templateUrl: './status-type.component.html',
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
export class StatusTypeComponent implements OnInit {
  public readonly list = inject(ListService);
  private statusTypeService = inject(StatusTypesService);
  private fb = inject(FormBuilder);
  private confirmation = inject(ConfirmationService);

  statusTypes = [];
  selectedStatusType = {} as GetStatusTypeForEditOutput;  // declare selectedStatusType
  form: FormGroup;
  isModalOpen = false;

  ngOnInit() {
    this.getStatusTypes();
  }


  getStatusTypes() {
    this.statusTypeService.getAll().subscribe((result) => {
      this.statusTypes = result.items;
      console.log(this.statusTypes);
    });
  }

  createStatusType() {
    this.selectedStatusType = {} as GetStatusTypeForEditOutput;
    this.selectedStatusType.statusType = {} as CreateOrEditStatusTypeDto;
    this.buildForm();
    this.isModalOpen = true;
  }

  editStatusType(id) {
    this.statusTypeService.getStatusTypeForEditById(id).subscribe(statusType => {
      this.selectedStatusType = statusType;
      console.log(this.selectedStatusType);
      this.buildForm();
      this.isModalOpen = true;
    });
  }

  delete(id) {
    console.log(id)
    this.confirmation.warn('::AreYouSureToDelete', '::AreYouSure').subscribe(status => {
      if (status === Confirmation.Status.confirm) {
        this.statusTypeService.delete(id).subscribe(() => this.getStatusTypes());
      }
    });
  }

  buildForm() {
    this.form = this.fb.group({
      name: [this.selectedStatusType.statusType.name || '', Validators.required],
      code: [this.selectedStatusType.statusType.code || '', Validators.required],
    });
  }

  save() {
    if (this.form.invalid) {
      return;
    }

    const formValue = this.form.value;
    const requestData = {
      ...formValue,
      id:this.selectedStatusType.statusType.id
    };

    console.log(requestData)
    let request = this.statusTypeService.createOrEditByInput(requestData);


    request.subscribe(() => {
      this.isModalOpen = false;
      this.form.reset();
      this.getStatusTypes();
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