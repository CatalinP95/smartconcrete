import {
    Component,
    ViewChild,
    Output,
    EventEmitter,
    TemplateRef,
    OnInit,
    inject,
} from '@angular/core';
import { CommonModule, formatDate } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { NgbModal, NgbModalRef } from '@ng-bootstrap/ng-bootstrap';
import { NgxDatatableModule } from '@swimlane/ngx-datatable';
import { finalize } from 'rxjs/operators';

import { LocalizationPipe, PermissionService } from '@abp/ng.core';
import { ToasterService } from '@abp/ng.theme.shared';
import { DeliveriesService } from '../proxy/deliveries';
import { GetDeliveryForEditOutput, DeliveryCompanyLookupTableDto, DeliveryOrderLookupTableDto, DeliveryStationLookupTableDto, DeliveryDriverCarLookupTableDto, CreateOrEditDeliveryDto } from '../proxy/deliveries/dtos';
import { OrdersService } from '../proxy/orders';
import { CreateOrEditOrderDto, OrderStatusLookupTableDto } from '../proxy/orders/dtos';

@Component({
    selector: 'createOrEditDeliveryModal',
    standalone: true,
    imports: [CommonModule, FormsModule, NgxDatatableModule, LocalizationPipe],
    templateUrl: './create-or-edit-delivery-modal.component.html',
})
export class CreateOrEditDeliveryModalComponent implements OnInit {
    // Referințe la modalele HTML
    @ViewChild('deliveryModalTpl', { static: true })
    deliveryModalTpl!: TemplateRef<any>;

    @ViewChild('driverCarTpl', { static: true })
    driverCarTpl!: TemplateRef<any>;

    @Output() modalSave = new EventEmitter<any>();

    // Injectări servicii
    private deliveriesService = inject(DeliveriesService);
    private ordersService = inject(OrdersService);
    private modalService = inject(NgbModal);
    private permissions = inject(PermissionService);
    private toaster = inject(ToasterService);

    private modalRef!: NgbModalRef;
    driverCarModalRef!: NgbModalRef;

    // Stări interne
    saving = false;
    disabledEditStatus = false;
    qttyDeliver = 0;
    initialQttyDeliver = 0;

    // Date principale
    delivery = {} as GetDeliveryForEditOutput;
    order = {} as CreateOrEditOrderDto;

    // Dropdown-uri
    allStatuses: OrderStatusLookupTableDto[] = [];
    allCompanys: DeliveryCompanyLookupTableDto[] = [];
    allOrders: DeliveryOrderLookupTableDto[] = [];
    allStations: DeliveryStationLookupTableDto[] = [];
    allCombinationDriverCar: DeliveryDriverCarLookupTableDto[] = [];

    ngOnInit(): void { }

    /** Deschide modalul de livrare (creare sau editare) */
    async show(
        order: CreateOrEditOrderDto,
        delivery?: GetDeliveryForEditOutput
    ): Promise<void> {
        this.order = order;
        this.delivery = delivery
            ? structuredClone(delivery)
            : ({ delivery: {} as CreateOrEditDeliveryDto } as GetDeliveryForEditOutput);


        const d = new Date(this.order.date);
        this.delivery.delivery.date = !isNaN(d.getTime())
            ? d.toISOString().substring(0, 10)
            : '';

        if (delivery == null) {
            this.delivery['key'] = this.generateGuid();


            this.delivery.delivery.clientId = order.clientId;
            this.delivery.delivery.productId = order.productId;
            this.delivery.delivery.orderId = order.id;
            this.delivery.delivery.address = (order as any).address;
            this.delivery.delivery.qttyOrder = order.requestVolume;
            this.delivery.delivery.qtty = 3;
            this.delivery.delivery.qtty2 = 6;
            this.delivery.delivery.qttyReturn = 0;
            this.delivery.clientDisplayProperty = order['client'];
            this.delivery.orderOrderCode = order.orderCode;
            this.delivery.product = order['product'];



            this.initialQttyDeliver = Number(order.deliveredVolume) || 0;
            this.qttyDeliver = this.initialQttyDeliver + this.delivery.delivery.qtty + this.delivery.delivery.qtty2;
        } else {
            this.delivery = structuredClone(delivery);
            this.delivery.orderOrderCode = this.order.orderCode;
            this.delivery.delivery.productId = order.productId;
            this.delivery.delivery.address = order['address'];
            this.delivery.product = order['product'];
            this.delivery.delivery.isReadOnly = delivery.isReadOnly;
            this.initialQttyDeliver =
                Number(order.deliveredVolume || 0) -
                Number(this.delivery.delivery.qtty || 0) -
                Number(this.delivery.delivery.qtty2 || 0);
            this.qttyDeliver = Number(order.deliveredVolume || 0);
        }

        this.disabledEditStatus =
            !!delivery?.isReadOnly &&
            !this.permissions.getGrantedPolicy('SmartConcrete.ChangeDelivery');

        await this.loadDropdowns();

        // Deschide modalul principal
        this.modalRef = this.modalService.open(this.deliveryModalTpl, {
            size: 'xl',
            backdrop: 'static',
            centered: true,
            scrollable: true,
            windowClass: 'delivery-modal-70'
        });
    }

    /** Închide modalul principal */
    close(): void {
        this.modalRef?.close();
        this.modalSave.emit(this.order.id);
    }

    /** Deschide lista de delegați / mașini */
    async onLoadCarDriver(): Promise<void> {
        this.allCombinationDriverCar = await this.deliveriesService
            .getAllCombinationOfDriverCarForDeliveryTableDropdown()
            .toPromise();

        this.driverCarModalRef = this.modalService.open(this.driverCarTpl, {
            size: 'lg',
            centered: true,
            scrollable: true,
        });
    }

    /** Selectează o combinație delegat-mașină */
    setCombi(c: DeliveryDriverCarLookupTableDto): void {
        this.delivery.delivery.driver = c.driver ?? '';
        this.delivery.delivery.car = c.car ?? '';
        this.driverCarModalRef?.close();
    }

    /** Recalculează cantitățile */
    qttyChange(): void {
        const d = this.delivery.delivery;
        d.qtty = Number(d.qtty || 0);
        d.qtty2 = Number(d.qtty2 || 0);
        this.qttyDeliver = (this.initialQttyDeliver || 0) + d.qtty + d.qtty2;
    }

    /** Dropdown loads */
    private async loadDropdowns(): Promise<void> {
        [this.allStatuses, this.allStations] =
            await Promise.all([
                this.deliveriesService.getAllStatusForDeliveryTableDropdown().toPromise(),
                this.deliveriesService.getAllStationForTableDropdown().toPromise(),
            ]);

    }

    /** La schimbarea stației => actualizează avize */
    async onStationChanged(): Promise<void> {
        const d = this.delivery.delivery;
        let series = d.noticeExp;
        if (d.notice2?.startsWith('FN')) series = d.notice2;

        const result = await this.deliveriesService
            .getNextCodesByStationIdAndSeries(d.stationId, series)
            .toPromise();

        if (result?.success) {
            d.noticeExp = result.notice1;
            d.notice2 = result.notice2;
        }
    }

    /** Salvare livrare */
    async save(): Promise<void> {
        const d = structuredClone(this.delivery.delivery);
        d.qtty = Number(d.qtty || 0);
        d.qtty2 = Number(d.qtty2 || 0);
        d.qttyReturn = Number(d.qttyReturn || 0);

        if (!d.car || !d.driver) {
            this.toaster.warn('Selectia delegatului si a masinii este necesara');
            return;
        }

        if (!d.stationId) {
            this.toaster.warn('Selectarea statiei este necesara');
            return;
        }

        if (
            d.noticeExp === d.notice2 &&
            d.noticeExp &&
            (!d.noticeExp.startsWith('FN.') || !d.notice2.startsWith('FN.'))
        ) {
            this.toaster.warn('Numarul de aviz trebuie sa fie unic');
            return;
        }

        const qttyDeliver = d.qtty + d.qtty2;
        if (d.qttyReturn > qttyDeliver) {
            this.toaster.warn('Cantitatea returnata nu poate fi mai mare decat cantitatile 1 si 2');
            return;
        }

        d.qttyDeliver = qttyDeliver;
        d.date = this.formatDate(d.date as any) as any;

        this.saving = true;
        const result = await this.deliveriesService
            .createOrEditByInput(d)
            .pipe(finalize(() => (this.saving = false)))
            .toPromise();

        if (result?.success) {
            this.toaster.success('SavedSuccessfullyDelivery');
            this.close();
        } else {
            this.toaster.error(result?.error?.message ?? 'Save error');
        }
    }

    /** Salvare comandă părinte */
    async saveOrder(): Promise<void> {
        if (this.order.date)
            this.order.date = this.formatDate(this.order.date as any) as any;

        const result = await this.ordersService
            .createOrEditByInput(this.order)
            .pipe(finalize(() => { }))
            .toPromise();

        if (result?.success) {
            this.modalSave.emit(result.orderId);
        } else {
            this.toaster.error(result?.error?.message ?? 'Save error');
        }
    }

    /** Format dată pentru backend (yyyy-MM-dd HH:mm:ss) */
    private formatDate(date: Date | string | null): string {
        if (!date) return '';
        const d = new Date(date);
        const pad = (n: number) => n.toString().padStart(2, '0');
        return (
            d.getFullYear() +
            '-' +
            pad(d.getMonth() + 1) +
            '-' +
            pad(d.getDate()) +
            ' ' +
            pad(d.getHours()) +
            ':' +
            pad(d.getMinutes()) +
            ':' +
            pad(d.getSeconds())
        );
    }

    /** Generează un GUID */
    generateGuid(): string {
        return 'xxxxxxxx-xxxx-4xxx-yxxx-xxxxxxxxxxxx'.replace(/[xy]/g, (c) => {
            const r = (Math.random() * 16) | 0;
            const v = c === 'x' ? r : (r & 0x3) | 0x8;
            return v.toString(16);
        });
    }


    private toBackendDateString(d: Date): any {
        // backend vechi așteaptă string; păstrăm formatul original
        return formatDate(d, 'yyyy-MM-dd HH:mm:ss', 'ro');
    }
}
