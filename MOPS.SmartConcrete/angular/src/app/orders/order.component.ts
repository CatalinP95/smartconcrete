
import {
    Component,
    OnInit,
    inject,
    HostListener,
    Optional,
    ViewChild
} from '@angular/core';
import {
    FormBuilder,
    FormsModule,
    ReactiveFormsModule
} from '@angular/forms';
import { CommonModule, formatDate } from '@angular/common';
import { NgbDatepickerModule, NgbDropdownModule, NgbDateStruct, NgbModule } from '@ng-bootstrap/ng-bootstrap';
import {
    ListService,
    LocalizationPipe,
    PermissionDirective,
    AutofocusDirective
} from '@abp/ng.core';
import {
    ConfirmationService,
    Confirmation,
    ModalComponent,
    ModalCloseDirective,
    NgxDatatableDefaultDirective,
    NgxDatatableListDirective
} from '@abp/ng.theme.shared';
import { NgxDatatableModule } from '@swimlane/ngx-datatable';

/** Proxies (adjust import paths to your generated proxies) */
import { OrdersService } from '../proxy/orders';
import { DeliveriesService } from '../proxy/deliveries';

import {
    GetAllOrdersInput,
    OrderStatusLookupTableDto
} from '../proxy/orders/dtos';
import {
    GetDeliveryForViewDto,
    DeliveryStationLookupTableDto,
    GetAllDeliveriesStationFilter
} from '../proxy/deliveries/dtos';

import { OrderSignalrService } from '../orders/order-signalr.service';
import { MentionDto } from '../proxy/mentions/dtos';
import { CreateOrEditOrderModalComponent } from './create-or-edit-order-modal.component';

@Component({
    selector: 'app-order',
    standalone: true,
    templateUrl: './order.component.html',
    imports: [
        CommonModule,
        FormsModule,
        NgbModule,
        ReactiveFormsModule,
        NgbDropdownModule,
        NgxDatatableModule,
        PermissionDirective,
        LocalizationPipe,

        CreateOrEditOrderModalComponent
    ],
    providers: [ListService],
})
export class OrderComponent implements OnInit {
    /** DI */
    public readonly list = inject(ListService);
    private fb = inject(FormBuilder);
    private confirmation = inject(ConfirmationService);
    private ordersService = inject(OrdersService);
    private deliveriesService = inject(DeliveriesService);
    private orderSignalr = inject(OrderSignalrService, { optional: true });
    mentions: MentionDto[] = [];
    constructor() { }

    /** Filters / state */
    dateFilter: Date = new Date();
    dateStruct: NgbDateStruct | null = null;
    selectedStatuses: string[] = [];
    selectedStations: string[] = [];
    isHovering = false;

    /** Prundaru P5 – full-text search across order / delivery grids */
    filterText = '';
    deliveryFilterText = '';
    /** Stored filtered copies — updated explicitly to avoid ngx-datatable infinite loops */
    filteredOrders: any[] = [];
    filteredDeliveries: GetDeliveryForViewDto[] = [];

    onFilterTextChange(): void {
        this.applyOrderFilter();
    }

    onDeliveryFilterTextChange(): void {
        this.applyDeliveryFilter();
    }

    private applyOrderFilter(): void {
        if (!this.filterText.trim()) {
            this.filteredOrders = this.orders;
            return;
        }
        const q = this.filterText.toLowerCase();
        this.filteredOrders = this.orders.filter(o =>
            (o.ClientName || '').toLowerCase().includes(q) ||
            (o.Product || '').toLowerCase().includes(q) ||
            (o.AddressDisplayProperty || '').toLowerCase().includes(q) ||
            (o.OrderCode || '').toLowerCase().includes(q) ||
            (o.Status || '').toLowerCase().includes(q) ||
            (o.ContactPerson || '').toLowerCase().includes(q)
        );
    }

    private applyDeliveryFilter(): void {
        if (!this.deliveryFilterText.trim()) {
            this.filteredDeliveries = this.deliveries;
            return;
        }
        const q = this.deliveryFilterText.toLowerCase();
        this.filteredDeliveries = this.deliveries.filter((d: any) =>
            (d.delivery?.driver || '').toLowerCase().includes(q) ||
            (d.delivery?.car || '').toLowerCase().includes(q) ||
            (d.clientDisplayProperty || '').toLowerCase().includes(q) ||
            (d.delivery?.noticeExp || '').toLowerCase().includes(q) ||
            (d.addressDisplayProperty || '').toLowerCase().includes(q)
        );
    }

    /** Schmidt P3 – map status text to CSS class for the badge */
    getStatusBadgeClass(status: string): string {
        if (!status) return 'sc-s-cancelled';
        const s = status.toLowerCase();
        if (s.includes('editare')) return 'sc-s-edit';
        if (s.includes('plan') || s.includes('aprobat')) return 'sc-s-plan';
        if (s.includes('execut') || s.includes('livrare') || s.includes('curs')) return 'sc-s-exec';
        if (s.includes('finalizat') || s.includes('livrat') || s.includes('inchis')) return 'sc-s-done';
        if (s.includes('anulat') || s.includes('cancel')) return 'sc-s-cancelled';
        if (s.includes('nou') || s.includes('new')) return 'sc-s-new';
        return 'sc-s-edit';
    }

    getStatusIcon(status: string): string {
        if (!status) return 'fa-ban';
        const s = status.toLowerCase();
        if (s.includes('editare')) return 'fa-pencil';
        if (s.includes('plan') || s.includes('aprobat')) return 'fa-check-circle';
        if (s.includes('execut') || s.includes('livrare') || s.includes('curs')) return 'fa-truck';
        if (s.includes('finalizat') || s.includes('livrat') || s.includes('inchis')) return 'fa-check-double';
        if (s.includes('anulat') || s.includes('cancel')) return 'fa-ban';
        if (s.includes('nou') || s.includes('new')) return 'fa-plus-circle';
        return 'fa-circle';
    }

    /** Data */
    orders: any[] = [];
    deliveries: GetDeliveryForViewDto[] = [];
    allStatuses: OrderStatusLookupTableDto[] = [];
    allStations: DeliveryStationLookupTableDto[] = [];
    uniqueStations: Array<{ id: string; displayName: string }> = [];

    /** Layout sizes */
    orderHeight = 360;
    avizHeight = 360;
    stationWidth = 220;
    @ViewChild('createOrEditOrderModal', { static: false })
    createOrEditOrderModal!: CreateOrEditOrderModalComponent;

    /** Permissions */
    onlyView = false; // set this from your permission service if needed

    ngOnInit(): void {
        // init date struct from today
        const d = new Date();
        this.dateStruct = { year: d.getFullYear(), month: d.getMonth() + 1, day: d.getDate() };

        // preload filters
        this.loadStatuses();
        this.loadStations().then(() => {
            // initial data
            this.getOrders();
            this.getDeliveries();
        });

        // optional SignalR live refresh
        try {
            this.orderSignalr?.init();
            this.orderSignalr?.addDatabaseUpdatedListener(() => {
                this.getOrders();
                this.getDeliveries();
                // eslint-disable-next-line no-console
                console.log('Database updated via SignalR');
            });
        } catch { }
        this.updateHeights();
    }

    ngOnDestroy(): void {
        try { this.orderSignalr?.disconnect(); } catch { }
    }

    /** Window resize -> recompute heights */
    @HostListener('window:resize', [])
    onWindowResize(): void {
        this.updateHeights();
    }

    private updateHeights(): void {
        const vh = window.innerHeight || 768;
        this.orderHeight = Math.max(260, Math.floor(vh * 0.48));
        this.avizHeight = Math.max(220, Math.floor(vh * 0.42));
    }

    // ---------- Filters / date helpers ----------
    currentDay(): void {
        const now = new Date();
        this.dateFilter = now;
        this.dateStruct = { year: now.getFullYear(), month: now.getMonth() + 1, day: now.getDate() };
        this.search();
    }

    minusDay(): void {
        const base = this.dateFromStruct(this.dateStruct) ?? new Date();
        base.setDate(base.getDate() - 1);
        this.dateFilter = base;
        this.dateStruct = { year: base.getFullYear(), month: base.getMonth() + 1, day: base.getDate() };
        this.search();
    }

    plusDay(): void {
        const base = this.dateFromStruct(this.dateStruct) ?? new Date();
        base.setDate(base.getDate() + 1);
        this.dateFilter = base;
        this.dateStruct = { year: base.getFullYear(), month: base.getMonth() + 1, day: base.getDate() };
        this.search();
    }

    onDateChanged(ds: NgbDateStruct | null): void {
        this.dateStruct = ds;
        const d = this.dateFromStruct(ds);
        if (d) {
            this.dateFilter = d;
            this.search();
        }
    }

    private dateFromStruct(ds: NgbDateStruct | null): Date | null {
        if (!ds) return null;
        return new Date(ds.year, ds.month - 1, ds.day);
        // hours: 00:00 local intentionally
    }

    // ---------- Load lookups ----------
    private async loadStatuses(): Promise<void> {
        const items = await this.ordersService.getAllStatusForTableDropdown().toPromise();

        this.allStatuses = items ?? [];
        console.log('Loaded statuses:', this.allStatuses);
    }

    private async loadStations(): Promise<void> {
        const items = await this.deliveriesService.getAllStationForTableDropdown().toPromise();
        this.allStations = items ?? [];
        // sync uniqueStations (dynamic columns) once
        this.uniqueStations = (this.allStations || []).map(s => ({
            id: String(s.id),
            displayName: s.displayName as unknown as string
        }));
        console.log('Loaded stations:', this.uniqueStations);
    }

    // ---------- Actions ----------
    search(): void {
        this.getOrders();
        this.getDeliveries();
    }

    onStatusChange(event: Event, statusId: string): void {
        const cb = event.target as HTMLInputElement;
        if (cb.checked) {
            if (!this.selectedStatuses.includes(statusId)) this.selectedStatuses.push(statusId);
        } else {
            this.selectedStatuses = this.selectedStatuses.filter(x => x !== statusId);
        }
        this.getOrders();
    }

    onStationChanged(event: Event, stationId: string): void {
        const cb = event.target as HTMLInputElement;
        if (cb.checked) {
            if (!this.selectedStations.includes(stationId)) this.selectedStations.push(stationId);
        } else {
            this.selectedStations = this.selectedStations.filter(x => x !== stationId);
        }
        this.getDeliveries();
    }

    async onStationChangedDropDown(stationId: string | null): Promise<void> {
        if (!stationId) return;
        try {
            const m = await this.ordersService.getMentionByStationByStationId(stationId as any).toPromise();
            this.mentions = m; // keep same field name as original
            console.log('Mentions loaded for station', stationId, this.mentions);

        } catch { }
    }

    // ---------- Data load ----------
    async getOrders(): Promise<void> {
        const dateStr = this.dateFilter
            ? formatDate(this.dateFilter, 'yyyy-MM-dd HH:mm:ss', 'en')
            : '';

        // In original code: getAll(clientId, date, selectedStatuses)
        // Here we pass empty clientId '' and arrays as needed



        const input = {
            selectedStatuses: this.selectedStatuses,
            clientIdFitter: '',
            dateFilter: dateStr
        } as GetAllOrdersInput;

        const res: any = await this.ordersService
            .getAllByInput(input)
            .toPromise();

        if (res?.orders) {
            this.orders = res.orders;
            console.log('Orders loaded:', this.orders);
            // ensure dynamic station columns exist in records (undefined -> '')
            this.uniqueStations.forEach(col => {
                this.orders.forEach(r => {
                    if (!(col.displayName in r)) r[col.displayName] = '';
                });
            });
        } else {
            this.orders = [];
        }
        this.applyOrderFilter();
    }

    async getDeliveries(): Promise<void> {
        const dateStr = this.dateFilter
            ? formatDate(this.dateFilter, 'yyyy-MM-dd HH:mm:ss', 'en')
            : '';
        const input = {
            dateFilter: dateStr,
            selectedStations: this.selectedStations
        } as GetAllDeliveriesStationFilter;

        const res = await this.deliveriesService
            .getAllDeliveriesStationFilterByInput(input)
            .toPromise();

        this.deliveries = res ?? [];
        this.applyDeliveryFilter();
    }

    // ---------- UI helpers ----------
    formatDateCell(d: any): string {
        if (!d) return '';
        const dt = new Date(d);
        return isNaN(dt.getTime()) ? '' : formatDate(dt, 'EEEE - dd.MM.yyyy', 'en');
    }

    formatDateDeliveryCell(d: any): string {
        if (!d) return '';
        const dt = new Date(d);
        return isNaN(dt.getTime()) ? '' : formatDate(dt, 'EEEE - dd.MM.yyyy - HH:mm', 'en');
    }

    /** Toolbar actions */
    createOrder(): void {
        this.createOrEditOrderModal.show();
    }

    editOrder(id: string): void {
        console.log(id)
        this.createOrEditOrderModal.show(id);
    }

    deleteOrder(order: any): void {
        this.confirmation.warn('::AreYouSureToDelete', '::AreYouSure').subscribe(status => {
            if (status === Confirmation.Status.confirm) {
                this.ordersService.deleteById(order.id).subscribe(() => this.search());
            }
        });
    }

    openDatepicker(dp: any) {
        setTimeout(() => dp.toggle(), 0);
    }
}
