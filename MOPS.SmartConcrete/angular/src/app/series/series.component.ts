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
import { SeriesService } from '../proxy/series';
import { CreateOrEditSerieDto, GetSerieForEditOutput, GetSerieForViewDto, SerieDto } from '../proxy/series/dtos';


@Component({
  selector: 'app-serie',
  templateUrl: './series.component.html',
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
export class SeriesComponent implements OnInit {
  public readonly list = inject(ListService);
  private serieService = inject(SeriesService);
  private fb = inject(FormBuilder);
  private confirmation = inject(ConfirmationService);

  series = [];
  stations = [];
  selectedSerie = {} as GetSerieForEditOutput;  // declare selectedSerie
  form: FormGroup;
  isModalOpen = false;

  ngOnInit() {
    this.getSeries();

  }


  getSeries() {
    this.serieService.getAll().subscribe((result) => {
      this.series = result.items;
      console.log(this.series);
    });
  }


  getStatusesType() {
    this.serieService.getAllStationForTableDropdown().subscribe((result) => {
      this.stations = result;
      console.log(this.stations);
    });
  }

  createSerie() {
    this.selectedSerie = {} as GetSerieForEditOutput;
    this.selectedSerie.serie = {} as CreateOrEditSerieDto;
    this.buildForm();
    this.getStatusesType();
    this.isModalOpen = true;
  }

  editSerie(id) {
    this.serieService.getSerieForEditById(id).subscribe(serie => {
      this.selectedSerie = serie;
      console.log(this.selectedSerie);
      this.buildForm();
      this.getStatusesType();
      this.isModalOpen = true;
    });
  }

  delete(id) {
    console.log(id)
    this.confirmation.warn('::AreYouSureToDelete', '::AreYouSure').subscribe(status => {
      if (status === Confirmation.Status.confirm) {
        this.serieService.delete(id).subscribe(() => this.getSeries());
      }
    });
  }

  buildForm() {
    this.form = this.fb.group({
      code: [this.selectedSerie.serie.code || '', Validators.required],
      stationId: [this.selectedSerie.serie.stationId ?? null, Validators.required],
      from: [
        this.selectedSerie.serie.from ? this.parseDate(this.selectedSerie.serie.from) : null,
        Validators.required,
      ],
      to: [
        this.selectedSerie.serie.to ? this.parseDate(this.selectedSerie.serie.to) : null,
        Validators.required,
      ],
    });
  }

  save() {
    console.log(this.form.invalid, this.form.value)
    if (this.form.invalid) {
      return;
    }

    const formValue = this.form.value;
    const requestData = {
      ...formValue,
      id: this.selectedSerie.serie.id,
      from: this.formatDate(formValue.from),
      to: this.formatDate(formValue.to),
    };

    console.log(requestData)
    let request = this.serieService.createOrEditByInput(requestData);


    request.subscribe(() => {
      this.isModalOpen = false;
      this.form.reset();
      this.getSeries();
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