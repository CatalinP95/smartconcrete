import {
    Component,
    ViewChild,
    Output,
    EventEmitter,
    OnInit,
    TemplateRef,
    inject,
} from '@angular/core';
import { CommonModule, formatDate } from '@angular/common';
import {
    FormsModule,
    ReactiveFormsModule,
} from '@angular/forms';
import {
    NgbModal,
    NgbModalRef,
    NgbDatepickerModule,
    NgbTimepickerModule,
} from '@ng-bootstrap/ng-bootstrap';
import { NgxDatatableModule } from '@swimlane/ngx-datatable';

import {
    ConfirmationService,
    Confirmation,
    ToasterService,
} from '@abp/ng.theme.shared';
import {
    LocalizationPipe,
    LocalizationService,
    PermissionService,
} from '@abp/ng.core';
import { OrdersService } from '../proxy/orders';
import { DeliveriesService } from '../proxy/deliveries';
import { ClientListDto } from '../proxy/client-lists/dtos';
import { ContactListDto } from '../proxy/contact-lists/dtos';
import { CreateOrEditOrderDto, OrderCompanyAddressLookupTableDto, OrderProductLookupTableDto, OrderStatusLookupTableDto, OrderElementLookupTableDto } from '../proxy/orders/dtos';
import { CreateOrEditDeliveryModalComponent } from './create-or-edit-delivery-modal.component';




@Component({
    selector: 'createOrEditOrderModal',
    standalone: true,
    templateUrl: './create-or-edit-order-modal.component.html',
    imports: [
        CommonModule,
        FormsModule,
        ReactiveFormsModule,
        NgbDatepickerModule,
        NgbTimepickerModule,
        NgxDatatableModule,
        LocalizationPipe,
        CreateOrEditDeliveryModalComponent,
    ],
})
export class CreateOrEditOrderModalComponent implements OnInit {
    // --- TemplateRefs pentru modale ng-bootstrap
    @ViewChild('orderModalTpl', { static: true }) orderModalTpl!: TemplateRef<any>;
    @ViewChild('contactsModalTpl', { static: true }) contactsModalTpl!: TemplateRef<any>;
    @ViewChild('createOrEditDeliveryModal', { static: false })
    createOrEditDeliveryModal!: CreateOrEditDeliveryModalComponent;
    ;
    @Output() modalSave = new EventEmitter<any>();

    // --- DI
    private ordersService = inject(OrdersService);
    private deliveriesService = inject(DeliveriesService);
    private modal = inject(NgbModal);
    private confirmation = inject(ConfirmationService);
    private toaster = inject(ToasterService);
    private l10n = inject(LocalizationService);
    private permissions = inject(PermissionService);

    // --- UI / State
    private modalRef!: NgbModalRef;
    contactModalRef!: NgbModalRef;

    active = false;
    saving = false;
    // compat: foloseam spinnerService.show/hide => togglăm o stare
    busy = false;
    deliveriesRows: any[] = [];
    // permisiuni
    permissionToAdd = false;
    onlyView = false;

    // DTO curent
    order: CreateOrEditOrderDto = {} as CreateOrEditOrderDto;

    // lookup-uri
    allCompanys: ClientListDto[] = [];
    allCompanyAddresss: OrderCompanyAddressLookupTableDto[] = [];
    allProducts: OrderProductLookupTableDto[] = [];
    allStatuses: OrderStatusLookupTableDto[] = [];
    allElements: OrderElementLookupTableDto[] = [];
    allContactList: ContactListDto[] = [];

    // display fields
    companyCompanyName = '';
    companyAddressDisplayProperty = '';
    product = '';

    // time picker (păstrăm format HH:mm)
    timeCustom: Date | null = null;

    // stări UI de editare
    disabledEditInput = false;
    disabledEditStatus = false;
    disabledEditAviz = false;

    // echivalent pentru “isReadOnly/isPlan/isInEdit/isInExec”
    private readonly states = {
        isReadOnly: { aviz: true, input: true, status: true },
        isPlan: { aviz: true, input: false, status: false },
        isInEdit: { aviz: true, input: false, status: false },
        isInExec: { aviz: false, input: true, status: false },
    } as const;


    ngOnInit(): void {
        // permisiune pentru butonul „Livrare nouă”
        this.permissionToAdd = this.permissions.getGrantedPolicy('SmartConcrete.Deliveries.Create') ?? false;

        // încărcări lookup
        this.initLookups();
    }

    // --- Localizare helper
    l(key: string): string {
        return this.l10n.instant(key);
    }

    // --- Deschidere/închidere modal
    show(orderId?: string | null): void {
        // reset state vizual
        this.active = true;
        if (!orderId) {
            // create
            this.resetForCreate();
        } else {
            // edit
            this.loadForEdit(orderId);
        }
        // deschide modal
        this.modalRef = this.modal.open(this.orderModalTpl, {
            size: 'xl',
            backdrop: 'static',
            centered: true,
            scrollable: true,
            windowClass: 'order-modal-98'
        });
    }

    close(): void {
        if (this.modalRef) {
            this.modalRef.close();
        }
        this.active = false;
        this.modalSave.emit(null);
    }

    // --- Inițializări create
    private async resetForCreate() {
        this.order = {} as CreateOrEditOrderDto;
        await this.getNextCodes();
        await this.getStationForNewOrder();

        this.order.createOrEditDeliveryDtos = [];
        this.order.date = this.toBackendDateString(new Date()); // setăm data curentă ca string backend
        this.order.statusId = "73E95D15-5A71-278A-E545-3A1D342796EC"; // „în editare” conform logicii
        this.companyCompanyName = '';
        this.companyAddressDisplayProperty = '';
        this.product = '';
        this.order.isExported = false;

        // ora 12:00 (HH:mm)
        this.timeCustom = new Date();
        this.timeCustom.setFullYear(1970, 0, 1);
        this.timeCustom.setHours(12, 0, 0, 0);

        // stări pentru „isInEdit”
        this.applyState(this.states.isInEdit);
    }

    // --- Încărcare edit
    private loadForEdit(orderId: any): void {
        this.deliveriesRows = [];
        this.busy = true;
        this.ordersService.getOrderForEditByInput(orderId).subscribe(async (result: any) => {
            // asigurăm chei pentru grilă
            result.order.createOrEditDeliveryDtos?.forEach((x: any) => (x['key'] = this.generateGuid()));
            this.order = result.order;
            this.deliveriesRows = [...result.order.createOrEditDeliveryDtos];
            // time -> timeCustom
            if (this.order.time) {
                const [h, m] = this.order.time.split(':').map((n: string) => parseInt(n, 10));
                this.timeCustom = new Date();
                this.timeCustom.setFullYear(1970, 0, 1);
                this.timeCustom.setHours(h || 0, m || 0, 0, 0);
            } else {
                this.timeCustom = null;
            }

            this.recalculateDeliveredQtty();
            await this.onClientChanged();

            this.companyCompanyName = result.clientName;
            this.companyAddressDisplayProperty = result.addressDisplayProperty;
            this.product = result.product;

            (this.order as any)['product'] = result.product;
            (this.order as any)['address'] = result.addressDisplayProperty;
            (this.order as any)['client'] = result.clientName;
            (this.order as any).isReadOnly = result.isReadOnly;

            const s =
                result.isReadOnly
                    ? this.states.isReadOnly
                    : result.isPlan
                        ? this.states.isPlan
                        : result.isInEdit
                            ? this.states.isInEdit
                            : result.isInExec
                                ? this.states.isInExec
                                : null;

            if (s) this.applyState(s);

            // dacă are permisiune de schimbare status, îl activăm
            if (this.permissions.getGrantedPolicy('SmartConcrete.ChangeOrder')) {
                this.disabledEditStatus = false;
            }

            await this.getAllProductForTableDropdown(this.order.addressId);
            this.busy = false;
        }, _ => {
            this.busy = false;
        });
    }

    private applyState(s: { aviz: boolean; input: boolean; status: boolean }) {
        this.disabledEditAviz = s.aviz;
        this.disabledEditInput = s.input;
        this.disabledEditStatus = s.status;
    }

    // --- Lookup loads
    private async initLookups() {
        await this.getAllStatusForTableDropdown();
        await this.getAllCompanyForTableDropdown();
    }

    async getNextCodes(): Promise<void> {
        const r = await this.ordersService.getNextOrderNo().toPromise();
        if (r?.success) {
            this.order.orderCode = r.orderNo;
        }
    }

    async getStationForNewOrder(): Promise<void> {
        const r = await this.ordersService.getStationForNewOrder().toPromise();
        (this.order as any).orderXStation = r;
    }

    async getAllStatusForTableDropdown(): Promise<void> {
        this.allStatuses = await this.ordersService.getAllStatusForTableDropdown().toPromise();
    }

    async getAllElementForTableDropdown(productId): Promise<void> {
        this.allElements = await this.ordersService.getAllElementForTableDropdownByProductId(productId).toPromise();
    }

    async getAllProductForTableDropdown(addressId: any): Promise<void> {
        this.allProducts = await this.ordersService
            .getAllProductForTableDropdownFiltredByCompanyIdByAddressId(addressId)
            .toPromise();
    }

    async getAllCompanyForTableDropdown(): Promise<void> {
        this.allCompanys = await this.ordersService.getAllCompanyForTableDropdown().toPromise();
        this.cleanUpCompanies();
    }

    // filtrare „companii valide”
    private cleanUpCompanies() {
        const valid = ['codFiscal_CI', 'firstName', 'lastName', 'nrInreg_CNP', 'numeClient'];
        this.allCompanys = this.allCompanys?.filter((c: any) =>
            Object.keys(c || {}).some((k) => k !== 'id' && valid.includes(k) && c[k] != null)
        );
    }

    // --- Selectori și schimbări
    async onClientChanged(): Promise<void> {
        this.allCompanyAddresss = [];
        if (!this.order.clientId) return;
        this.allCompanyAddresss = await this.ordersService
            .getAllCompanyAddressForTableDropdownFiltredByCompanyIdByCompanyId(this.order.clientId)
            .toPromise();
    }

    async onAddressChanged(): Promise<void> {
        if (this.order.addressId) {
            const addr = this.allCompanyAddresss.find((x) => x.id === this.order.addressId);
            (this.order as any)['address'] = addr?.displayName ?? '';
            // reset contact + produs pe schimbare adresă
            this.order.contactPerson = '';
            this.order.phone = '';
            this.order.productId = null;
            this.allProducts = await this.ordersService
                .getAllProductForTableDropdownFiltredByCompanyIdByAddressId(this.order.addressId)
                .toPromise();
        }
    }

    async onProductChanged(): Promise<void> {
        if (this.order.productId) {
            const prod = this.allProducts.find((x) => x.id === this.order.productId);
            (this.order as any)['product'] = prod?.displayName ?? '';

            await this.getAllElementForTableDropdown(this.order.productId);
        }
    }

    // --- Contacte
    async onLoadContactList(): Promise<void> {
        if (!this.order.addressId) {
            this.toaster.info('Este necesar să alegi o adresă');
            return;
        }
        this.allContactList = await this.ordersService
            .getAllContactPersonDropdownFiltredByCompanyIdByAddressId(this.order.addressId)
            .toPromise();

        this.contactModalRef = this.modal.open(this.contactsModalTpl, {
            size: 'lg',
            centered: true,
            backdrop: 'static',
            keyboard: false,
        });
    }

    onRowSelect(contact: ContactListDto): void {
        this.order.contactPerson = contact?.firstName ?? '';
        this.order.phone = contact?.phone ?? '';
        this.contactModalRef.close();
    }



    // --- Date/Time (backend așteaptă string „yyyy-MM-dd HH:mm:ss”)
    onDateChange(dateString: string | null) {
        if (!dateString) return;
        const d = new Date(dateString);
        this.order.date = this.toBackendDateString(d);
    }

    onTimeChange(value: { hour: number; minute: number } | null) {
        if (!value) return;
        const hh = `${(value.hour ?? 0)}`.padStart(2, '0');
        const mm = `${(value.minute ?? 0)}`.padStart(2, '0');
        this.order.time = `${hh}:${mm}`;
        if (!this.timeCustom) {
            this.timeCustom = new Date();
            this.timeCustom.setFullYear(1970, 0, 1);
        }
        this.timeCustom.setHours(+hh, +mm, 0, 0);
    }

    private toBackendDateString(d: Date): any {
        // backend vechi așteaptă string; păstrăm formatul original
        return formatDate(d, 'yyyy-MM-dd HH:mm:ss', 'ro');
    }

    // --- Validări
    private checkCompleteForm(): boolean {
        const phoneOk =
            !this.order.phone ||
            (this.order.phone.length >= 10 &&
                this.order.phone.length <= 15 &&
                /^[0-9]*$/.test(this.order.phone));

        if (!this.order.clientId) {
            this.toaster.warn('Clientul este obligatoriu');
            return false;
        }
        if (!this.order.addressId) {
            this.toaster.warn('Adresa este obligatorie');
            return false;
        }
        if (!this.order.productId) {
            this.toaster.warn('Codul este obligatoriu');
            return false;
        }
        if (!phoneOk) {
            this.toaster.warn('Numarul este invalid!');
            return false;
        }

        const sumStations =
            ((this.order as any).orderXStation || [])
                .map((t: any) => Number(t.orderXStation?.qtty || 0))
                .reduce((a: number, b: number) => a + b, 0) || 0;

        if (sumStations > (Number(this.order.requestVolume) || 0)) {
            this.toaster.warn('Volumul solicitat este mai mic decat suma cantitatilor din statii!');
            return false;
        }
        return true;
    }

    // --- Salvare
    save(): void {

        if (!this.checkCompleteForm()) return;

        this.busy = true;

        // normalize date string; propage în livrări
        const orderDateString = this.order.date || this.toBackendDateString(new Date());
        this.order.date = orderDateString;

        (this.order.createOrEditDeliveryDtos as any[])?.forEach((e: any) => {
            e.delivery.date = orderDateString;
        });

        console.log(this.order);
        this.ordersService.createOrEditByInput(this.order).subscribe({
            next: (res: any) => {
                this.toaster.success('SavedSuccessfullyOrder');
                this.busy = false;
                this.loadForEdit(res?.orderId ?? this.order?.id); // doar reîncarci
            },
            error: () => (this.busy = false),
        });
    }

    saveAndClose(): void {
        if (!this.checkCompleteForm()) return;

        this.saving = true;

        const orderDateString = this.order.date || this.toBackendDateString(new Date());
        this.order.date = orderDateString;
        (this.order.createOrEditDeliveryDtos as any[])?.forEach((e: any) => (e.delivery.date = orderDateString));

        this.ordersService.createOrEditByInput(this.order).subscribe({
            next: () => {
                this.toaster.success('SavedSuccessfullyOrder');
                this.saving = false;
                this.close();
            },
            error: () => (this.saving = false),
        });
    }

    // --- Livrări
    createDelivery(): void {
        if ((this.order as any).isReadOnly) {
            this.toaster.warn('Nu se pot executa modificări pe un document executat sau anulat!');
            return;
        }
        if (!this.order.clientId) {
            this.toaster.warn('Selecție client necesară!');
            return;
        }
        if (!this.order.addressId) {
            this.toaster.warn('Selecție adresă necesară!');
            return;
        }
        if (!this.order.productId) {
            this.toaster.warn('Selecție cod ciment necesară!');
            return;
        }

        // dacă e nou și nu are id, salvăm întâi
        if (!(this.order as any).id) {
            this.save();
            return;
        }


        this.createOrEditDeliveryModal.show(this.order, null);
    }

    editDelivery(row: any): void {

        const deliveryEdit = (this.order.createOrEditDeliveryDtos as any[]).find((t: any) => t['key'] === row.key);
        this.createOrEditDeliveryModal.show(this.order, deliveryEdit);
    }

    deleteDelivery(row: any) {
        const deliveryId = row?.delivery?.id;
        if (!deliveryId) {
            // doar scoatem din listă dacă nu e încă în DB
            const idx = (this.order.createOrEditDeliveryDtos as any[]).indexOf(row as any);
            if (idx > -1) {
                (this.order.createOrEditDeliveryDtos as any[]).splice(idx, 1);
                this.toaster.success('SuccessfullyDeleted');
                this.recalculateDeliveredQtty();
                this.deliveriesRows = [...this.order.createOrEditDeliveryDtos as any[]];
            }
            return;
        }

        this.confirmation
            .warn('::AreYouSureToDelete', '::AreYouSure')
            .subscribe((status) => {
                if (status === Confirmation.Status.confirm) {
                    this.deliveriesService.deleteById(deliveryId).subscribe(() => {
                        const i = (this.order.createOrEditDeliveryDtos as any[]).indexOf(row as any);
                        if (i > -1) (this.order.createOrEditDeliveryDtos as any[]).splice(i, 1);
                        this.toaster.success('SuccessfullyDeleted');
                        this.recalculateDeliveredQtty();
                    });
                }
            });
    }

    onDeliveryModalClose(orderId?: any): void {
        // se re-deschide modalul de comenzi; dacă avem id-ul, reîncarcăm
        if (orderId) {
             this.loadForEdit(orderId);
        }
    }

    // --- Calcule
    recalculateDeliveredQtty() {
        const sum =
            (this.order.createOrEditDeliveryDtos as any[])
                ?.filter((t: any) => t.delivery?.statusId !== 29)
                ?.map((t: any) => Number(t.delivery?.qtty || 0) + Number(t.delivery?.qtty2 || 0))
                ?.reduce((a: number, b: number) => a + b, 0) ?? 0;

        (this.order as any).deliveredVolume = sum;
    }

    // --- Helpers
    generateGuid(): string {
        return 'xxxxxxxx-xxxx-4xxx-yxxx-xxxxxxxxxxxx'.replace(/[xy]/g, (c) => {
            const r = (Math.random() * 16) | 0;
            const v = c === 'x' ? r : (r & 0x3) | 0x8;
            return v.toString(16);
        });
    }
}
