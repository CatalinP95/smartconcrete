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
import { ElementsService } from '../proxy/elements';
import { CreateOrEditElementDto, GetElementForEditOutput, GetElementForViewDto, ElementDto } from '../proxy/elements/dtos';
import { ProductsService } from '../proxy/products';


@Component({
  selector: 'app-element',
  templateUrl: './element.component.html',
  imports: [
    CommonModule,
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
export class ElementComponent implements OnInit {
  public readonly list = inject(ListService);
  private elementService = inject(ElementsService);
  private productService = inject(ProductsService);
  private fb = inject(FormBuilder);
  private confirmation = inject(ConfirmationService);

  elements = [];
  products = [];
  selectedElement = {} as GetElementForEditOutput;  // declare selectedElement
  form: FormGroup;
  isModalOpen = false;

  ngOnInit() {
    this.getElements();
    this.getProducts();
  }


  getElements() {
    this.elementService.getAll().subscribe((result) => {
      this.elements = result.items;
      console.log(this.elements);
    });
  }


  getProducts() {
    this.productService.getAll().subscribe((result) => {
      this.products = result.items;
      console.log(this.products);
    });
  }

  createElement() {
    this.selectedElement = {} as GetElementForEditOutput;
    this.selectedElement.element = {} as CreateOrEditElementDto;
    this.buildForm();
    this.isModalOpen = true;
  }

  editElement(id) {
    this.elementService.getElementForEditById(id).subscribe(element => {
      this.selectedElement = element;
      console.log(this.selectedElement);
      this.buildForm();
      this.isModalOpen = true;
    });
  }

  delete(id) {
    console.log(id)
    this.confirmation.warn('::AreYouSureToDelete', '::AreYouSure').subscribe(status => {
      if (status === Confirmation.Status.confirm) {
        this.elementService.delete(id).subscribe(() => this.getElements());
      }
    });
  }

  buildForm() {
    this.form = this.fb.group({
      name: [this.selectedElement.element.name || '', Validators.required],
      isActive: [this.selectedElement.element.isActive || '', Validators.required],
    });
    this.selectedElement.element.createOrEditElementXProductDtos = this.selectedElement?.element.createOrEditElementXProductDtos ?? [];
  }

  save() {
    if (this.form.invalid) {
      return;
    }

    const formValue = this.form.value;
    const requestData = {
      ...formValue,
      createOrEditElementXProductDtos: this.selectedElement.element.createOrEditElementXProductDtos.map(a => ({
        ...a,
      })),
      id: this.selectedElement.element.id
    };

    console.log(requestData)
    let request = this.elementService.createOrEditByInput(requestData);


    request.subscribe(() => {
      this.isModalOpen = false;
      this.form.reset();
      this.getElements();
    });
  }


  addProduct() {
    this.selectedElement.element.createOrEditElementXProductDtos.push({
      id: null,
      productId: null,
    });
  }

  // DELETE ROW
  deleteProduct(index: number) {
    this.selectedElement.element.createOrEditElementXProductDtos.splice(index, 1);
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