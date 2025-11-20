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
import { StatusesService } from '../proxy/statuses';
import { CreateOrEditStatusDto, GetStatusForEditOutput, GetStatusForViewDto, StatusDto } from '../proxy/statuses/dtos';


@Component({
  selector: 'app-status',
  templateUrl: './status.component.html',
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
export class StatusComponent implements OnInit {
  public readonly list = inject(ListService);
  private statusService = inject(StatusesService);
  private fb = inject(FormBuilder);
  private confirmation = inject(ConfirmationService);

  statuses = [];
  statusesType = [];
  selectedStatus = {} as GetStatusForEditOutput;  // declare selectedStatus
  form: FormGroup;
  isModalOpen = false;

  ngOnInit() {
    this.getStatuses();

  }


  getStatuses() {
    this.statusService.getAll().subscribe((result) => {
      this.statuses = result.items;
      console.log(this.statuses);
    });
  }

  getStatusesType() {
    this.statusService.getAllStatusTypeForTableDropdown().subscribe((result) => {
      this.statusesType = result;
      console.log(this.statusesType);
    });
  }

  createStatus() {
    this.selectedStatus = {} as GetStatusForEditOutput;
    this.selectedStatus.status = {} as CreateOrEditStatusDto;
    this.buildForm();
    this.getStatusesType();
    this.isModalOpen = true;
  }

  editStatus(id) {
    this.statusService.getStatusForEditById(id).subscribe(status => {
      this.selectedStatus = status;
      console.log(this.selectedStatus);
      this.buildForm();
      this.getStatusesType();
      this.isModalOpen = true;
    });
  }

  delete(id) {
    console.log(id)
    this.confirmation.warn('::AreYouSureToDelete', '::AreYouSure').subscribe(status => {
      if (status === Confirmation.Status.confirm) {
        this.statusService.delete(id).subscribe(() => this.getStatuses());
      }
    });
  }

  buildForm() {
    this.form = this.fb.group({
      name: [this.selectedStatus.status.name || '', Validators.required],
      color: [this.selectedStatus.status.color || '', Validators.required],
      code: [this.selectedStatus.status.code || '', Validators.required],
      statusTypeId: [this.selectedStatus.status.statusTypeId ?? null, Validators.required],
    });
  }

  save() {
    if (this.form.invalid) {
      return;
    }

    const formValue = this.form.value;
    const requestData = {
      ...formValue,
      id: this.selectedStatus.status.id
    };

    console.log(requestData)
    let request = this.statusService.createOrEditByInput(requestData);


    request.subscribe(() => {
      this.isModalOpen = false;
      this.form.reset();
      this.getStatuses();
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