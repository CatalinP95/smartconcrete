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
import { PositionsService } from '../proxy/positions';
import { CreateOrEditPositionDto, GetPositionForEditOutput, GetPositionForViewDto, PositionDto } from '../proxy/positions/dtos';


@Component({
  selector: 'app-position',
  templateUrl: './position.component.html',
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
export class PositionComponent implements OnInit {
  public readonly list = inject(ListService);
  private positionService = inject(PositionsService);
  private fb = inject(FormBuilder);
  private confirmation = inject(ConfirmationService);

  positions = [];
  selectedPosition = {} as GetPositionForEditOutput;  // declare selectedPosition
  form: FormGroup;
  isModalOpen = false;

  ngOnInit() {
    this.getPositions();
  }


  getPositions() {
    this.positionService.getAll().subscribe((result) => {
      this.positions = result.items;
      console.log(this.positions);
    });
  }

  createPosition() {
    this.selectedPosition = {} as GetPositionForEditOutput;
    this.selectedPosition.position = {} as CreateOrEditPositionDto;
    this.buildForm();
    this.isModalOpen = true;
  }

  editPosition(id) {
    this.positionService.getPositionForEditById(id).subscribe(position => {
      this.selectedPosition = position;
      console.log(this.selectedPosition);
      this.buildForm();
      this.isModalOpen = true;
    });
  }

  delete(id) {
    console.log(id)
    this.confirmation.warn('::AreYouSureToDelete', '::AreYouSure').subscribe(status => {
      if (status === Confirmation.Status.confirm) {
        this.positionService.delete(id).subscribe(() => this.getPositions());
      }
    });
  }

  buildForm() {
    this.form = this.fb.group({
      name: [this.selectedPosition.position.name || '', Validators.required],
    });
  }

  save() {
    if (this.form.invalid) {
      return;
    }

    const formValue = this.form.value;
    const requestData = {
      ...formValue,
      id:this.selectedPosition.position.id
    };

    console.log(requestData)
    let request = this.positionService.createOrEditByInput(requestData);


    request.subscribe(() => {
      this.isModalOpen = false;
      this.form.reset();
      this.getPositions();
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