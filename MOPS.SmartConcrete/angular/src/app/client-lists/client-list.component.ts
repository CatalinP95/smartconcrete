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
  ModalComponent,
  PageAlertService,
  ToasterService
} from '@abp/ng.theme.shared';
import { ClientListsService } from '../proxy/client-lists';
import { CreateOrEditClientListDto, GetClientListForEditOutput, GetClientListForViewDto, ClientListDto } from '../proxy/client-lists/dtos';
import { AnafRegistru, AnafsService } from '../proxy/anafs';
import { AddressDto } from '../proxy/addresses/dtos';
import { first } from 'rxjs';
import { NomenclatureCitiesService } from '../proxy/nomenclature-cities';
import { ClientAttachDto } from '../proxy/client-attachs/dtos';
import { NomenclatureDistrictsService } from '../proxy/nomenclature-districts';
import { ClientXCodeProductLookupTableDto } from '../proxy/client-xcodes/dtos';


@Component({
  selector: 'app-clientList',
  templateUrl: './client-list.component.html',
  imports: [
    FormsModule,
    CommonModule,
    ReactiveFormsModule,
    NgbDatepickerModule,
    NgxDatatableModule,
    NgbDropdownModule,
    ModalComponent,
    PermissionDirective,
    ModalCloseDirective,
    LocalizationPipe,
  ],
  providers: [ListService],
})
export class ClientListComponent implements OnInit {

  public readonly list = inject(ListService);
  private clientListService = inject(ClientListsService);
  private _anafsServiceProxy = inject(AnafsService);
  private _citiesServiceProxy = inject(NomenclatureCitiesService);
  private _districtServiceProxy = inject(NomenclatureDistrictsService)
  private fb = inject(FormBuilder);
  private confirmation = inject(ConfirmationService);
  private toaster = inject(ToasterService);
  clientLists = [];
  partners = [];
  selectedClientList = {} as GetClientListForEditOutput;  // declare selectedClientList
  form: FormGroup;
  isModalOpen = false;
  resultAnaf: AnafRegistru;
  districts: any[] = [];
  cities: any[] = [];              // lista completă, dacă vrei cache global
  filteredCities: any[] = [];      // listă pentru UI (ex: adresa selectată)npm start
  selectedAddress: any;
  clientList = {} as CreateOrEditClientListDto;
  fileInfos: ClientAttachDto[] = [];
  uploadedFiles: File[] = [];
  allProducts: ClientXCodeProductLookupTableDto[];


  ngOnInit() {
    this.resultAnaf = {} as AnafRegistru;
    this.fileInfos = [];
    this.getClientLists();
    this.getDistricts();
    this.getAllProductForTableDropdown();
  }


  getClientLists() {
    this.clientListService.getAll().subscribe((result) => {
      this.clientLists = result;
    });
  }


  getPartnersLists() {
    this.clientListService.getAllPartnerForTableDropdown().subscribe((result) => {
      this.partners = result;
    });
  }

  createClientList() {
    this.selectedClientList = {} as GetClientListForEditOutput;
    this.selectedClientList.clientList = {} as CreateOrEditClientListDto;
    this.clientList = {} as CreateOrEditClientListDto;
    // ✅ Inițializare corectă
    this.selectedClientList.clientList.addresses = [];
    this.selectedClientList.clientList.clientAttachList = [];
    this.selectedClientList.clientList.addresses = [];
    this.uploadedFiles = [];
    this.fileInfos = [];
    this.selectedAddress = null;

    this.buildForm();
    this.getPartnersLists();

    this.isModalOpen = true;
  }

  editClientList(id: string): void {
    // resetăm starea pentru fiecare deschidere
    this.fileInfos = [];
    this.uploadedFiles = [];
    this.selectedAddress = null;

    this.clientListService.getClientListForEditById(id).subscribe(async (result) => {
      // 1️⃣ setăm modelul principal
      this.selectedClientList = result;
      this.clientList = result.clientList;
      console.log('Client loaded:', this.clientList);



      // 3️⃣ încărcăm lista de parteneri
      this.getPartnersLists();

      this.buildForm();

      // încărcăm fișierele (dacă există)
      if (result.clientAttachList?.length) {
        this.fileInfos = result.clientAttachList.map(a => ({
          name: a.name,
          file: a.file
        })) as ClientAttachDto[];


        this.uploadedFiles = this.fileInfos
          .filter(f => !!f.file)
          .map(f => {
            try {
              // 🔹 Extragem partea base64
              const base64 = f.file.includes(',') ? f.file.split(',')[1] : f.file;

              // 🔹 Determinăm MIME-ul din extensia numelui
              const ext = f.name.split('.').pop()?.toLowerCase() ?? '';
              let mime = 'application/octet-stream';
              switch (ext) {
                case 'pdf': mime = 'application/pdf'; break;
                case 'txt': mime = 'text/plain'; break;
                case 'doc': mime = 'application/msword'; break;
                case 'docx': mime = 'application/vnd.openxmlformats-officedocument.wordprocessingml.document'; break;
                case 'jpg':
                case 'jpeg': mime = 'image/jpeg'; break;
                case 'png': mime = 'image/png'; break;
                case 'gif': mime = 'image/gif'; break;
                case 'bmp': mime = 'image/bmp'; break;
                case 'tif':
                case 'tiff': mime = 'image/tiff'; break;
              }

              // 🔹 Convertim base64 → bytes
              const byteChars = atob(base64);
              const byteNums = Array.from(byteChars, c => c.charCodeAt(0));
              const blob = new Blob([new Uint8Array(byteNums)], { type: mime });

              // 🔹 Creăm un File real cu numele original (inclusiv extensia)
              return new File([blob], f.name, { type: mime });
            } catch (err) {
              console.error('Eroare la reconstruirea fișierului:', f.name, err);
              return null;
            }
          })
          .filter((f): f is File => f !== null); // eliminăm eventualele null-uri
      }

      // 5️⃣ dacă clientul are adrese, generăm cheile interne (pentru abp-table)
      if (Array.isArray(this.selectedClientList.clientList.addresses) && this.selectedClientList.clientList.addresses.length > 0) {
        let keyAddress = 0;
        this.selectedClientList.clientList.addresses.forEach(address => {
          address['keyAddress'] = keyAddress++;
          if (address.contactLists?.length) {
            let keyContact = 0;
            address.contactLists.forEach(c => (c['keyContactList'] = keyContact++));
          } else {
            address.contactLists = [];
          }
          if (address.clientXCodes?.length) {
            let keyCXC = 0;
            address.clientXCodes.forEach(x => (x['keyCXC'] = keyCXC++));
          } else {
            address.clientXCodes = [];
          }
        });
      } else {
        this.selectedClientList.clientList.addresses = [];
      }

      // 6️⃣ dacă trebuie, încărcăm și orașele după județe
      const districtList = this.selectedClientList.clientList.addresses
        .filter(t => !!t.districtCodeId)
        .map(t => t.districtCodeId);

      if (districtList.length > 0) {
        await this.getAllCitiesBySelectedDistrict(districtList);
      }

      // 7️⃣ actualizăm lista de orașe asignate
      if (Array.isArray(result.assignedCities) && result.assignedCities.length > 0) {
        result.assignedCities.forEach(elem => {
          if (!this.cities.find(t => t.id === elem.id)) {
            this.cities.push(elem);
          }
        });
      }
      this.isModalOpen = true;
    });


  }
  delete(id) {

    this.confirmation.warn('::AreYouSureToDelete', '::AreYouSure').subscribe(status => {
      if (status === Confirmation.Status.confirm) {
        this.clientListService.delete(id).subscribe(() => this.getClientLists());
      }
    });
  }

  buildForm() {
    const c = this.selectedClientList?.clientList ?? {} as CreateOrEditClientListDto;

    if (this.form) {
      this.form.patchValue({
        firstName: c.firstName || '',
        lastName: c.lastName || '',
        numeClient: c.numeClient || '',
        e_Mail: c.e_Mail || '',
        telefon: c.telefon || '',
        codFiscal_CI: c.codFiscal_CI || '',
        nrInreg_CNP: c.nrInreg_CNP || '',
        obsModifyByContract: c.obsModifyByContract || '',
        partnerId: c.partnerId ?? null,
      });
    } else {
      this.form = this.fb.group({
        firstName: [c.firstName || '', Validators.required],
        lastName: [c.lastName || '', Validators.required],
        numeClient: [c.numeClient || '', Validators.required],
        e_Mail: [c.e_Mail || '', [Validators.required, Validators.email]],
        telefon: [c.telefon || '', Validators.required],
        codFiscal_CI: [c.codFiscal_CI || '', Validators.required],
        nrInreg_CNP: [c.nrInreg_CNP || '', Validators.required],
        obsModifyByContract: [c.obsModifyByContract || ''],
        partnerId: [c.partnerId ?? null, Validators.required],
      });
    }

    // ✅ populăm atașamentele
    this.fileInfos = this.selectedClientList?.clientAttachList ?? [];

    // ✅ populăm adresele
    this.selectedClientList.clientList.addresses = this.selectedClientList?.clientList?.addresses ?? [];

  }

  save(): void {

    for (const key in this.form.controls) {
      const control = this.form.get(key);
      if (control?.invalid) {
        console.warn(`❌ ${key} invalid:`, control.errors);
      }
    }
    console.log('Form value:', this.form.value);
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }


    // verificări suplimentare business
    if (!this.checkToSave()) {
      return;
    }

    const formValue = this.form.value;

    const requestData = {
      ...formValue,
      id: this.selectedClientList.clientList.id,
      addresses: this.selectedClientList.clientList.addresses.map(a => ({
        ...a,
        contactLists: a.contactLists?.map(c => ({ ...c })) ?? [],
        clientXCodes: a.clientXCodes?.map(x => ({ ...x })) ?? []
      })),
      clientAttachList: this.fileInfos.map(f => ({
        name: f.name,
        file: f.file
      }))
    };

    console.log('save request', requestData);

    this.clientListService.createOrEditByInput(requestData).subscribe({
      next: () => {
        this.isModalOpen = false;
        this.form.reset();
        this.uploadedFiles = [];
        this.fileInfos = [];
        this.selectedAddress = null;
        this.getClientLists();
        this.toaster.success('Client salvat cu succes');
      },
      error: (err) => {
        console.error(err);
        this.toaster.error('Eroare la salvare client');
      }
    });
  }

  checkToSave(): boolean {
    const v = this.form.getRawValue();

    const PARTNER_PF = '0A951399-EB33-45DB-ACB2-E8E180BD43C2';
    const PARTNER_PJ = 'A16B3CE8-293B-4B24-A6FF-E249BE44F08E';

    const partnerId = (v.partnerId || '').toUpperCase();

    // Denumire client
    if (v.numeClient != null) {
      if (v.numeClient.trim().length < 3) {
        this.toaster.warn("* Introduceti denumirea clientului!");
        return false;
      }
      if (/[`'"~]/.test(v.numeClient)) {
        this.toaster.warn("* Denumirea nu poate conține ghilimele/apostrofuri sau ~,`.");
        return false;
      }
    }

    // Email
    if (v.e_Mail) {
      if (!this.isEmailAddress(v.e_Mail)) {
        this.toaster.warn("* Adresa de email nu este valida.");
        return false;
      }
      if (v.e_Mail.includes(' ')) {
        this.toaster.warn("* Adresa de e-mail nu poate conține spații.");
        return false;
      }
      if (!v.e_Mail.includes('@')) {
        this.toaster.warn("* Adresa de e-mail trebuie să conțină '@'.");
        return false;
      }
    }

    // Persoană juridică (PJ)
    if (partnerId === PARTNER_PJ) {
      if (!v.codFiscal_CI || v.codFiscal_CI.length < 3) {
        this.toaster.warn("* Introduceti codul fiscal în format corect.");
        return false;
      }
      if (v.nrInreg_CNP && v.nrInreg_CNP !== '-' && v.nrInreg_CNP.length < 5) {
        this.toaster.warn("* Introduceti numărul de înregistrare corect.");
        return false;
      }
      if (!this.validateCIF(v.codFiscal_CI)) {
        this.toaster.warn("* CUI incorect.");
        return false;
      }
      if (!v.numeClient || v.numeClient.length === 0) {
        this.toaster.warn("* Numele clientului este obligatoriu.");
        return false;
      }
    }

    // Persoană fizică (PF)
    if (partnerId === PARTNER_PF) {
      if (!v.nrInreg_CNP || v.nrInreg_CNP.length < 13) {
        this.toaster.warn("* Introduceti CNP-ul corect (13 cifre).");
        return false;
      }
      if (!v.firstName?.length) {
        this.toaster.warn("* Prenumele este obligatoriu.");
        return false;
      }
      if (!v.lastName?.length) {
        this.toaster.warn("* Numele este obligatoriu.");
        return false;
      }
    }

    return true;
  }


  // ✅ Selectare adresă pentru detalii
  selectAddress(addr: any): void {
    this.selectedAddress = addr;
  }

  // ✅ Adăugare adresă nouă
  addAddress(): void {
    const newAddress = {
      country: 'Romania',
      districtCodeId: '',
      cityCodeId: '',
      street: '',
      no: '',
      additionalInfo: '',
      clientXCodes: [],
      contactLists: [],
      keyAddress: this.generateUUID()
    };

    this.selectedClientList.clientList.addresses = [...(this.selectedClientList.clientList.addresses ?? []), newAddress];
    this.selectedAddress = newAddress;
  }

  // ✅ Ștergere adresă
  deleteAddress(addr: any): void {
    if (!confirm('Sigur ștergi această adresă?')) return;
    this.selectedClientList.clientList.addresses = this.selectedClientList.clientList.addresses.filter(a => a['keyAddress'] !== addr.keyAddress);
    if (this.selectedAddress?.keyAddress === addr.keyAddress) {
      this.selectedAddress = null;
    }
  }

  async getAllProductForTableDropdown(): Promise<void> {
    this.allProducts = [];
    const result = await this.clientListService.getAllProductForTableDropdown().toPromise();
    this.allProducts = result;
  }

  // ✅ Coduri
  addCode(): void {
    if (!this.selectedAddress) return;
    const newCode = {
      productDisplayName: '',
      productId: null,
      keyCXC: this.generateUUID()
    };
    this.selectedAddress.clientXCodes = [...this.selectedAddress.clientXCodes, newCode];
  }

  deleteCode(code: any): void {
    this.selectedAddress.clientXCodes = this.selectedAddress.clientXCodes.filter(c => c.keyCXC !== code.keyCXC);
  }

  // ✅ Contacte
  addContact(): void {
    if (!this.selectedAddress) return;
    const newContact = {
      firstName: '',
      lastName: '',
      position: '',
      phone: '',
      email: '',
      coments: '',
      keyContactList: this.generateUUID()
    };
    this.selectedAddress.contactLists = [...this.selectedAddress.contactLists, newContact];
  }

  deleteContact(contact: any): void {
    this.selectedAddress.contactLists = this.selectedAddress.contactLists.filter(c => c.keyContactList !== contact.keyContactList);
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


  searchCui(): void {
    const partnerId = this.form.get('partnerId')?.value;
    const codFiscal = this.form.get('codFiscal_CI')?.value?.trim();

    // validări
    if (!partnerId || partnerId.toUpperCase() !== 'A16B3CE8-293B-4B24-A6FF-E249BE44F08E') {
      this.toaster.warn('* Căutarea funcționează doar pentru persoane juridice (PJ).', 'Ops');
      return;
    }

    if (!codFiscal) {
      this.toaster.warn('* CUI necesar.', 'Ops');
      return;
    }

    if (!this.validateCIF(codFiscal)) {
      this.toaster.warn('* CUI incorect.', 'Ops');
      return;
    }

    // apel ANAF
    this._anafsServiceProxy.getReportByCui(codFiscal).pipe(first()).subscribe({
      next: (result) => {
        if (!result?.succes) {
          this.toaster.warn(result?.message ?? 'Eroare ANAF', 'Ops');
          return;
        }

        if (result.cod === 200 || result.cod === 0) {
          const found = result.found?.[0];
          if (!found) {
            this.toaster.warn('Nu au fost găsite date pentru acest CUI.', 'Ops');
            return;
          }

          // actualizare model intern
          const client = this.selectedClientList.clientList;
          client.nrInreg_CNP = found.nrRegCom;
          client.numeClient = found.denumire;
          client.telefon = found.telefon;
          client.scpTVA = found.scpTVA;

          // actualizare formular (UI)
          this.form.patchValue({
            nrInreg_CNP: found.nrRegCom,
            firstName: found.denumire,
            telefon: found.telefon,
            scpTVA: found.scpTVA
          });

          // construire adresă
          const address: AddressDto = {
            districtCodeId: this.districts.filter(t => t.cod == found.dcod_Judet)[0]?.id,
            cityCodeId: found.cityCodeId,
            street: found.ddenumire_Strada,
            no: found.dnumar_Strada,
            additionalInfo: found.ddetalii_Adresa,
            country: 'Romania',
            clientXCodes: [],
            contactLists: [],
          };
          (address as any).keyAddress = this.generateUUID();

          // adaugă adresa dacă nu există
          const exists = client.addresses?.some(
            a => a.districtCodeId === address.districtCodeId && a.cityCodeId === address.cityCodeId
          );
          this.onDistrictChange(address.districtCodeId);
          if (!exists) {
            client.addresses = [...(client.addresses || []), address];
          }

          this.resultAnaf = found;
        }
      },
      error: () => { this.toaster.error('Eroare la comunicarea cu serverul ANAF.') }
    });
  }

  async getAllCitiesBySelectedDistrict(districtIds: string[]): Promise<void> {
    for (const id of districtIds) {
      await this._citiesServiceProxy.getAllByDistrictByDistrictId(id).toPromise().then(result => {
        result.forEach(c => {
          if (!this.cities.find(x => x.id === c.id)) {
            this.cities.push(c);
          }
        });
      });
    }
  }

  getDistricts(): void {
    this._districtServiceProxy.getAll().subscribe(result => {
      this.districts = result;
    });
  }



  onDistrictChange(districtCodeId: string): void {
    if (!districtCodeId) {
      return;
    }

    this._citiesServiceProxy.getAllByDistrictByDistrictId(districtCodeId).subscribe(result => {
      if (!result) return;

      // opțional: păstrezi un cache fără duplicate
      const uniqueMap = new Map<string, any>(this.cities.map(c => [c.id, c]));
      result.forEach(c => { if (!uniqueMap.has(c.id)) uniqueMap.set(c.id, c); });
      this.cities = Array.from(uniqueMap.values());


      // dacă orașul selectat nu aparține noului județ -> resetează
      if (this.selectedAddress &&
        this.selectedAddress.cityCodeId &&
        !result.some(c => c.id === this.selectedAddress.cityCodeId)) {
        this.selectedAddress.cityCodeId = null;
      }
    });
  }



  // Dacă vrei o funcție simplă de filtrare locală (fără apel API):
  getCitiesForDistrict(districtCodeId: string): any[] {

    if (!districtCodeId) {
      return this.cities;
    } else {
      var district = this.districts.find(d => d.id === districtCodeId);

      return this.cities.filter(c => c.jud_cod === district.cod);
    }
  }

  isEmailAddress(value: string): boolean {
    const emailRegex = /^[^\s@]+@[^\s@]+\.[^\s@]+$/;
    return emailRegex.test(value || '');
  }



  async onFileSelected(evt: Event): Promise<void> {
    const input = evt.target as HTMLInputElement;
    if (!input?.files?.length) return;

    const files = Array.from(input.files);
    this.uploadedFiles.push(...files);
    // construiește ModelUploadFile[] (DataURL) pentru trimitere la backend
    const readers = files.map(file => {
      return new Promise<ClientAttachDto>((resolve, reject) => {
        const reader = new FileReader();
        reader.onload = () => {
          try {
            const mf: ClientAttachDto = {
              name: file.name,
              file: String(reader.result) // DataURL
            };
            resolve(mf);
          } catch {
            reject({ name: '', file: '' } as ClientAttachDto);
          }
        };

        reader.onerror = () => {
          reject({ name: '', file: '' } as ClientAttachDto);
        };

        reader.readAsDataURL(file);
      });
    });

    const newInfos = await Promise.all(readers);
    // dacă vrei să eviți duplicate după nume:
    const byName = new Map(this.fileInfos.map(f => [f.name, f]));
    newInfos.forEach(f => byName.set(f.name, f));
    this.fileInfos = Array.from(byName.values());
  }


  openFile(file: File): void {
    if (!(file instanceof File)) {
      console.error('Obiectul nu este un File valid:', file);
      return;
    }

    try {
      // 🔹 creează un URL temporar din fișierul nativ
      const url = URL.createObjectURL(file);

      // 🔹 deschide într-o filă nouă
      window.open(url, '_blank');

      // 🔹 eliberează memoria după 10 secunde
      setTimeout(() => URL.revokeObjectURL(url), 10000);
    } catch (error) {
      console.error('Eroare la deschiderea fișierului:', error);
    }
  }



  clearFile(): void {
    this.uploadedFiles = [];
    this.fileInfos = [];
  }

  removeFile(file: File): void {
    this.uploadedFiles = this.uploadedFiles.filter(f => f !== file);
    this.fileInfos = this.fileInfos.filter(fi => fi.name !== file.name);
  }

  removeFileList(file: ClientAttachDto): void {
    this.fileInfos = this.fileInfos.filter(f => f.name !== file.name);
    this.uploadedFiles = this.uploadedFiles.filter(f => f.name !== file.name);
  }


  generateUUID() {
    var d = new Date().getTime();//Timestamp
    var d2 = ((typeof performance !== 'undefined') && performance.now && (performance.now() * 1000)) || 0;//Time in microseconds since page-load or 0 if unsupported
    return 'xxxxxxxx-xxxx-4xxx-yxxx-xxxxxxxxxxxx'.replace(/[xy]/g, function (c) {
      var r = Math.random() * 16;//random number between 0 and 16
      if (d > 0) {//Use timestamp until depleted
        r = (d + r) % 16 | 0;
        d = Math.floor(d / 16);
      } else {//Use microseconds since page-load if supported
        r = (d2 + r) % 16 | 0;
        d2 = Math.floor(d2 / 16);
      }
      return (c === 'x' ? r : (r & 0x3 | 0x8)).toString(16);
    });
  }

  validateCIF(cif) {
    // Daca este string, elimina atributul fiscal si spatiile
    if (!Number.isInteger(cif)) {
      cif = cif.trim();
      cif = cif.toUpperCase();
      if (cif.indexOf('RO') === 0) {
        cif = cif.substring(cif.length, 2);
      }
      if (cif.indexOf('R') === 0) {
        cif = cif.substring(cif.length, 1);
      }
    }

    // daca are mai mult de 10 cifre sau mai putin de 2, nu-i valid
    if (cif.length > 10 || cif.length < 2) {
      this.toaster.warn("Ops", 'Codul fiscal nu este valid');
    }

    // numarul de control
    var v = 753217532;

    // extrage cifra de control
    var c1 = cif % 10;
    cif = this.float2int(cif / 10);

    // executa operatiile pe cifre
    var t = 0;
    while (cif > 0) {
      t += (cif % 10) * (v % 10);
      cif = this.float2int(cif / 10);
      v = this.float2int(v / 10);
    }

    // aplica inmultirea cu 10 si afla modulo 11
    var c2 = t * 10 % 11;
    // daca modulo 11 este 10, atunci cifra de control este 0
    if (c2 == 10) {
      c2 = 0;
    }

    return c1 === c2;
  }

  float2int(value) {
    return value | 0;
  }
}