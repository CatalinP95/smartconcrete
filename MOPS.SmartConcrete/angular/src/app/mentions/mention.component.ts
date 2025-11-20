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
import { MentionsService } from '../proxy/mentions';
import { CreateOrEditMentionDto, GetMentionForEditOutput, GetMentionForViewDto, MentionDto } from '../proxy/mentions/dtos';


@Component({
  selector: 'app-mention',
  templateUrl: './mention.component.html',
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
export class MentionComponent implements OnInit {
  public readonly list = inject(ListService);
  private mentionService = inject(MentionsService);
  private fb = inject(FormBuilder);
  private confirmation = inject(ConfirmationService);

  mentions = [];
  stations = [];
  selectedMention = {} as GetMentionForEditOutput;  // declare selectedMention
  form: FormGroup;
  isModalOpen = false;

  ngOnInit() {
    this.getMentions();
  }


  getStation() {
    this.mentionService.getAllStationForTableDropdown().subscribe((result) => {
      this.stations = result;
      console.log(this.stations);
    });
  }

  getMentions() {
    this.mentionService.getAll().subscribe((result) => {
      this.mentions = result.items;
      console.log(this.mentions);
    });
  }

  createMention() {
    this.selectedMention = {} as GetMentionForEditOutput;
    this.selectedMention.mention = {} as CreateOrEditMentionDto;
    this.buildForm();
    this.getStation();
    this.isModalOpen = true;
  }

  editMention(id) {
    this.mentionService.getMentionForEditById(id).subscribe(mention => {
      this.selectedMention = mention;
      console.log(this.selectedMention);
      this.buildForm();
      this.getStation();
      this.isModalOpen = true;
    });
  }

  delete(id) {
    console.log(id)
    this.confirmation.warn('::AreYouSureToDelete', '::AreYouSure').subscribe(status => {
      if (status === Confirmation.Status.confirm) {
        this.mentionService.delete(id).subscribe(() => this.getMentions());
      }
    });
  }

  buildForm() {
    this.form = this.fb.group({
      text: [this.selectedMention.mention.text || '', Validators.required],
      stationId: [this.selectedMention.mention.stationId ?? null, Validators.required],
      date: [
        this.selectedMention.mention.date ? this.parseDate(this.selectedMention.mention.date) : null,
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
      id: this.selectedMention.mention.id,
      date: this.formatDate(formValue.date),
    };

    console.log(requestData)
    let request = this.mentionService.createOrEditByInput(requestData);


    request.subscribe(() => {
      this.isModalOpen = false;
      this.form.reset();
      this.getMentions();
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