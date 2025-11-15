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
import { StationsService } from '../proxy/stations';
import { CreateOrEditStationDto, GetStationForEditOutput, GetStationForViewDto, StationDto } from '../proxy/stations/dtos';


@Component({
  selector: 'app-station',
  templateUrl: './station.component.html',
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
export class StationComponent implements OnInit {
  public readonly list = inject(ListService);
  private stationService = inject(StationsService);
  private fb = inject(FormBuilder);
  private confirmation = inject(ConfirmationService);

  stations = [];
  selectedStation = {} as GetStationForEditOutput;  // declare selectedStation
  form: FormGroup;
  isModalOpen = false;

  ngOnInit() {
    this.getStations();
  }


  getStations() {
    this.stationService.getAll().subscribe((result) => {
      this.stations = result.items;
      console.log(this.stations);
    });
  }

  createStation() {
    this.selectedStation = {} as GetStationForEditOutput;
    this.selectedStation.station = {} as CreateOrEditStationDto;
    this.buildForm();
    this.isModalOpen = true;
  }

  editStation(id) {
    this.stationService.getStationForEditById(id).subscribe(station => {
      this.selectedStation = station;
      console.log(this.selectedStation);
      this.buildForm();
      this.isModalOpen = true;
    });
  }

  delete(id) {
    console.log(id)
    this.confirmation.warn('::AreYouSureToDelete', '::AreYouSure').subscribe(status => {
      if (status === Confirmation.Status.confirm) {
        this.stationService.delete(id).subscribe(() => this.getStations());
      }
    });
  }

  buildForm() {
    this.form = this.fb.group({
      name: [this.selectedStation.station.name || '', Validators.required],
      code: [this.selectedStation.station.code || '', Validators.required],
      address: [this.selectedStation.station.address || '', Validators.required],
    });
  }

  save() {
    if (this.form.invalid) {
      return;
    }

    const formValue = this.form.value;
    const requestData = {
      ...formValue,
      id:this.selectedStation.station.id
    };

    console.log(requestData)
    let request = this.stationService.createOrEditByInput(requestData);


    request.subscribe(() => {
      this.isModalOpen = false;
      this.form.reset();
      this.getStations();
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