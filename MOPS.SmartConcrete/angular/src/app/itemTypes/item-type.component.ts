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
import { ItemTypesService } from '../proxy/item-types';
import { CreateOrEditItemTypeDto, GetItemTypeForEditOutput, GetItemTypeForViewDto, ItemTypeDto } from '../proxy/item-types/dtos';


@Component({
  selector: 'app-itemType',
  templateUrl: './item-type.component.html',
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
export class ItemTypeComponent implements OnInit {
  public readonly list = inject(ListService);
  private itemTypeService = inject(ItemTypesService);
  private fb = inject(FormBuilder);
  private confirmation = inject(ConfirmationService);

  itemTypes = [];
  selectedItemType = {} as GetItemTypeForEditOutput;  // declare selectedItemType
  form: FormGroup;
  isModalOpen = false;

  ngOnInit() {
    this.getItemTypes();
  }


  getItemTypes() {
    this.itemTypeService.getAll().subscribe((result) => {
      this.itemTypes = result.items;
      console.log(this.itemTypes);
    });
  }

  createItemType() {
    this.selectedItemType = {} as GetItemTypeForEditOutput;
    this.selectedItemType.itemType = {} as CreateOrEditItemTypeDto;
    this.buildForm();
    this.isModalOpen = true;
  }

  editItemType(id) {
    this.itemTypeService.getItemTypeForEditById(id).subscribe(itemType => {
      this.selectedItemType = itemType;
      console.log(this.selectedItemType);
      this.buildForm();
      this.isModalOpen = true;
    });
  }

  delete(id) {
    console.log(id)
    this.confirmation.warn('::AreYouSureToDelete', '::AreYouSure').subscribe(status => {
      if (status === Confirmation.Status.confirm) {
        this.itemTypeService.delete(id).subscribe(() => this.getItemTypes());
      }
    });
  }

  buildForm() {
    this.form = this.fb.group({
      name: [this.selectedItemType.itemType.name || '', Validators.required],
      code: [this.selectedItemType.itemType.code || '', Validators.required],
    });
  }

  save() {
    if (this.form.invalid) {
      return;
    }

    const formValue = this.form.value;
    const requestData = {
      ...formValue,
      id: this.selectedItemType.itemType.id
    };

    console.log(requestData)
    let request = this.itemTypeService.createOrEditByInput(requestData);


    request.subscribe(() => {
      this.isModalOpen = false;
      this.form.reset();
      this.getItemTypes();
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