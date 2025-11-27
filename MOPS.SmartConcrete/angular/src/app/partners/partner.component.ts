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
import { PartnersService } from '../proxy/partners';
import { CreateOrEditPartnerDto, GetPartnerForEditOutput, GetPartnerForViewDto, PartnerDto } from '../proxy/partners/dtos';


@Component({
  selector: 'app-partner',
  templateUrl: './partner.component.html',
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
export class PartnerComponent implements OnInit {
  public readonly list = inject(ListService);
  private partnerService = inject(PartnersService);
  private fb = inject(FormBuilder);
  private confirmation = inject(ConfirmationService);

  partners = [];
  selectedPartner = {} as GetPartnerForEditOutput;  // declare selectedPartner
  form: FormGroup;
  isModalOpen = false;

  ngOnInit() {
    this.getPartners();
  }


  getPartners() {
    this.partnerService.getAll().subscribe((result) => {
      this.partners = result.items;
      console.log(this.partners);
    });
  }

  createPartner() {
    this.selectedPartner = {} as GetPartnerForEditOutput;
    this.selectedPartner.partner = {} as CreateOrEditPartnerDto;
    this.buildForm();
    this.isModalOpen = true;
  }

  editPartner(id) {
    this.partnerService.getPartnerForEditById(id).subscribe(partner => {
      this.selectedPartner = partner;
      console.log(this.selectedPartner);
      this.buildForm();
      this.isModalOpen = true;
    });
  }

  delete(id) {
    console.log(id)
    this.confirmation.warn('::AreYouSureToDelete', '::AreYouSure').subscribe(status => {
      if (status === Confirmation.Status.confirm) {
        this.partnerService.delete(id).subscribe(() => this.getPartners());
      }
    });
  }

  buildForm() {
    this.form = this.fb.group({
      name: [this.selectedPartner.partner.name || '', Validators.required],
    });
  }

  save() {
    if (this.form.invalid) {
      return;
    }

    const formValue = this.form.value;
    const requestData = {
      ...formValue,
      id:this.selectedPartner.partner.id
    };

    console.log(requestData)
    let request = this.partnerService.createOrEditByInput(requestData);


    request.subscribe(() => {
      this.isModalOpen = false;
      this.form.reset();
      this.getPartners();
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