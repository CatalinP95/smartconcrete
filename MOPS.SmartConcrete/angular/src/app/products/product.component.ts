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
import { ProductsService } from '../proxy/products';
import { CreateOrEditProductDto, GetProductForEditOutput, GetProductForViewDto, ProductDto } from '../proxy/products/dtos';
import { ItemTypeDto } from '../proxy/item-types/dtos';
import { MeasuringUnitDto } from '../proxy/measuring-units/dtos';


@Component({
  selector: 'app-product',
  templateUrl: './product.component.html',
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
export class ProductComponent implements OnInit {
  public readonly list = inject(ListService);
  private productService = inject(ProductsService);
  private fb = inject(FormBuilder);
  private confirmation = inject(ConfirmationService);

  products = [];
  selectedProduct = {} as GetProductForEditOutput;  // declare selectedProduct
  form: FormGroup;
  isModalOpen = false;
  itemTypes = [];
  measuringUnits = [];

  ngOnInit() {
    this.getProducts();
    this.getItemType();
    this.getMeasuringUnit();
  }


  getProducts() {
    this.productService.getAll().subscribe((result) => {
      this.products = result.items;
      console.log(this.products);
    });
  }


  getItemType() {
    this.productService.getAllItemTypeForTableDropdown().subscribe((result) => {
      this.itemTypes = result;
      console.log(this.itemTypes)
    });
  }

  getMeasuringUnit() {
    this.productService.getAllMeasuringUnitForTableDropdown().subscribe((result) => {
      this.measuringUnits = result;
    });
  }

  createProduct() {
    this.selectedProduct = {} as GetProductForEditOutput;
    this.selectedProduct.product = {} as CreateOrEditProductDto;
    this.buildForm();
    this.isModalOpen = true;
  }

  editProduct(id) {
    this.productService.getProductForEditById(id).subscribe(product => {
      this.selectedProduct = product;
      console.log(this.selectedProduct);
      this.buildForm();
      this.isModalOpen = true;
    });
  }

  delete(id) {
    console.log(id)
    this.confirmation.warn('::AreYouSureToDelete', '::AreYouSure').subscribe(status => {
      if (status === Confirmation.Status.confirm) {
        this.productService.delete(id).subscribe(() => this.getProducts());
      }
    });
  }

  buildForm() {
    const c = this.selectedProduct.product ?? {} as CreateOrEditProductDto;
    this.form = this.fb.group({
      name: [c.name || '', Validators.required],
      class: [c.class || '', Validators.required],
      description: [c.description || ''],
      itemTypeId: [c.itemTypeId || '', Validators.required],
      measuringUnitId: [c.measuringUnitId || '', Validators.required],
      isActive: [c.isActive || '', Validators.required],
    });
    this.selectedProduct.productBillOfMaterialsDtos = this.selectedProduct?.productBillOfMaterialsDtos ?? [];
  }

  save() {
    if (this.form.invalid) {
      return;
    }

    const formValue = this.form.value;
    const requestData = {
      ...formValue,
      productBillOfMaterials: this.selectedProduct.productBillOfMaterialsDtos.map(a => ({
        ...a,
      })),
      id: this.selectedProduct.product.id
    };


    console.log(requestData)
    let request = this.productService.createOrEditByInput(requestData);


    request.subscribe(() => {
      this.isModalOpen = false;
      this.form.reset();
      this.getProducts();
    });
  }



  // ADD NEW ROW
  addProductMaterial() {
    this.selectedProduct.productBillOfMaterialsDtos.push({
      id: null,
      toConsumeId: null,
      measuringUnitId: null,
      qtty: 1
    });
  }

  // DELETE ROW
  deleteProductMaterial(index: number) {
    this.selectedProduct.productBillOfMaterialsDtos.splice(index, 1);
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