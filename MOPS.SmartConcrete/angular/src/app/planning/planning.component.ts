import { Component, inject, OnDestroy, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { PermissionDirective } from '@abp/ng.core';
import { Confirmation, ConfirmationService, ToasterService } from '@abp/ng.theme.shared';
import { DayPlanDto, LookaheadDto, PlanningService, SlotLoadDto } from '../proxy/planning';
import {
  MaterialProjectionDto,
  MaterialStockDto,
  SupplyOrderDto,
  SupplyService,
  SupplyStatusDto,
  UpdateMaterialStockInput,
} from '../proxy/supply';
import { EventScenarioDto, EventsService, ExternalEventDto } from '../proxy/events';
import { MailboxSignalrService } from '../mailbox/mailbox-signalr.service';

// Plan și aprovizionare: capacitate, stocuri, comenzi la furnizori, evenimente
@Component({
  selector: 'app-planning',
  templateUrl: './planning.component.html',
  imports: [CommonModule, FormsModule, PermissionDirective],
})
export class PlanningComponent implements OnInit, OnDestroy {
  private planning = inject(PlanningService);
  private supply = inject(SupplyService);
  private events = inject(EventsService);
  private signalr = inject(MailboxSignalrService);
  private confirmation = inject(ConfirmationService);
  private toaster = inject(ToasterService);

  readonly slotBackground: Record<string, string> = {
    ok: '#d1e7dd',
    aproape: '#fff3cd',
    depasit: '#f8d7da',
  };
  readonly supplyStateColors: Record<string, string> = {
    Propusa: 'bg-warning text-dark',
    Trimisa: 'bg-primary',
    Confirmata: 'bg-success',
    Intarziata: 'bg-danger',
    Respinsa: 'bg-secondary',
    Livrata: 'bg-dark',
  };
  readonly supplyStateLabels: Record<string, string> = {
    Propusa: 'Așteaptă aprobarea',
    Trimisa: 'Trimisă furnizorului',
    Confirmata: 'Confirmată',
    Intarziata: 'Întârziată',
    Respinsa: 'Respinsă',
    Livrata: 'Livrată',
  };
  readonly supplyFilters = [
    { value: '', label: 'Toate' },
    { value: 'Propusa', label: 'De aprobat' },
    { value: 'Trimisa', label: 'Trimise' },
    { value: 'Confirmata', label: 'Confirmate' },
    { value: 'Intarziata', label: 'Întârziate' },
  ];
  readonly eventStateColors: Record<string, string> = {
    Nou: 'bg-primary',
    Evaluat: 'bg-warning text-dark',
    Notificat: 'bg-success',
    Inchis: 'bg-secondary',
    Eroare: 'bg-danger',
  };
  readonly eventKindIcons: Record<string, string> = {
    vreme: 'fa-cloud-showers-heavy',
    trafic: 'fa-road',
    statie: 'fa-industry',
    altul: 'fa-exclamation-circle',
  };
  readonly recommendationLabels: Record<string, string> = {
    muta: 'mutare',
    notifica: 'înștiințare',
    verifica: 'verificare',
  };
  readonly riskColors: Record<string, string> = {
    ridicat: 'bg-danger',
    mediu: 'bg-warning text-dark',
    scazut: 'bg-info text-dark',
  };

  lookahead: LookaheadDto | null = null;
  status: SupplyStatusDto | null = null;
  stocks: MaterialStockDto[] = [];
  orders: SupplyOrderDto[] = [];
  eventList: ExternalEventDto[] = [];
  scenarios: EventScenarioDto[] = [];
  selectedEvent: ExternalEventDto | null = null;
  selectedEventId: string | null = null;

  days = 7;
  orderFilter = '';
  editing: Record<string, UpdateMaterialStockInput> = {};
  expanded = new Set<string>();
  busy: string | null = null;
  loadingPlan = false;

  private unsubscribe: Array<() => void> = [];
  private timer?: ReturnType<typeof setInterval>;

  ngOnInit() {
    this.events.getScenarios().subscribe(list => (this.scenarios = list));
    this.refresh();
    this.signalr.init().catch(() => undefined);
    for (const event of ['SupplyUpdated', 'EventsUpdated', 'DatabaseUpdated', 'InboxUpdated']) {
      this.unsubscribe.push(this.signalr.on(event, () => this.refresh()));
    }
    // Plasă de siguranță dacă SignalR nu e disponibil.
    this.timer = setInterval(() => this.refresh(), 20000);
  }

  ngOnDestroy() {
    this.unsubscribe.forEach(fn => fn());
    if (this.timer) {
      clearInterval(this.timer);
    }
  }

  refresh() {
    this.refreshPlan();
    this.supply.getStatus().subscribe(status => (this.status = status));
    this.supply.getStocks().subscribe(list => (this.stocks = list));
    this.refreshOrders();
    this.events.getAll().subscribe(list => {
      this.eventList = list;
      if (this.selectedEventId) {
        this.loadEvent(this.selectedEventId);
      } else if (list.length > 0) {
        this.selectEvent(list[0]);
      }
    });
  }

  refreshPlan() {
    this.loadingPlan = true;
    this.planning.getLookahead({ days: this.days }).subscribe({
      next: plan => {
        this.lookahead = plan;
        this.loadingPlan = false;
      },
      error: () => (this.loadingPlan = false),
    });
  }

  refreshOrders() {
    this.supply.getOrders({ stateFilter: this.orderFilter || undefined, maxResultCount: 100 }).subscribe(list => (this.orders = list));
  }

  setOrderFilter(value: string) {
    this.orderFilter = value;
    this.refreshOrders();
  }

  // --- Planul pe intervale ---

  stationCodes(): string[] {
    const first = this.lookahead?.days?.[0];
    return first ? first.stations.map(s => s.station) : [];
  }

  times(): string[] {
    const first = this.lookahead?.days?.[0]?.stations?.[0];
    return first ? first.slots.map(s => s.time) : [];
  }

  slot(day: DayPlanDto, station: string, time: string): SlotLoadDto | undefined {
    return day.stations.find(s => s.station === station)?.slots.find(s => s.time === time);
  }

  slotStyle(slot?: SlotLoadDto): Record<string, string> {
    if (!slot || slot.loadM3 <= 0) {
      return { background: '#f8f9fa' };
    }
    return { background: this.slotBackground[slot.status] ?? '#f8f9fa' };
  }

  slotTitle(slot?: SlotLoadDto): string {
    if (!slot || slot.loadM3 <= 0) {
      return 'liber';
    }
    const orders = slot.orders.length ? ` · ${slot.orders.join(', ')}` : '';
    return `${slot.loadM3} / ${slot.capacityM3} mc · ${slot.pumpsUsed} pompe · ${slot.trucksUsed} camioane${orders}`;
  }

  // --- Stocuri ---

  startEdit(stock: MaterialStockDto) {
    this.editing[stock.id] = {
      quantity: stock.quantity,
      reorderPoint: stock.reorderPoint,
      minOrderQty: stock.minOrderQty,
      autoOrderMaxQty: stock.autoOrderMaxQty,
      leadTimeDays: stock.leadTimeDays,
      supplierName: stock.supplierName,
      supplierEmail: stock.supplierEmail,
    };
  }

  cancelEdit(stock: MaterialStockDto) {
    delete this.editing[stock.id];
  }

  saveEdit(stock: MaterialStockDto) {
    const input = this.editing[stock.id];
    if (!input) {
      return;
    }
    this.supply.updateStock(stock.id, input).subscribe({
      next: () => {
        delete this.editing[stock.id];
        this.toaster.success('Stocul a fost actualizat; agentul recalculează la următoarea rulare.');
        this.refresh();
      },
      error: err => this.toaster.error(err?.error?.error?.message ?? 'Stocul nu a putut fi salvat.'),
    });
  }

  projection(stock: MaterialStockDto): MaterialProjectionDto | undefined {
    return this.status?.projections?.find(p => p.materialCode === stock.code);
  }

  shortages(): MaterialProjectionDto[] {
    return (this.status?.projections ?? []).filter(p => !!p.shortageDate);
  }

  // --- Comenzi la furnizori ---

  toggle(order: SupplyOrderDto) {
    if (this.expanded.has(order.id)) {
      this.expanded.delete(order.id);
    } else {
      this.expanded.add(order.id);
    }
  }

  approve(order: SupplyOrderDto) {
    this.confirmation
      .warn(`Trimiteți comanda de ${order.quantity} ${order.unit} ${order.materialName} către ${order.supplierName}?`, 'Confirmare')
      .subscribe(result => {
        if (result === Confirmation.Status.confirm) {
          this.supply.approve(order.id).subscribe({
            next: () => {
              this.toaster.success('Comanda a plecat către furnizor.');
              this.refresh();
            },
            error: err => this.toaster.error(err?.error?.error?.message ?? 'Comanda nu a putut fi trimisă.'),
          });
        }
      });
  }

  reject(order: SupplyOrderDto) {
    this.supply.reject(order.id).subscribe(() => this.refresh());
  }

  delivered(order: SupplyOrderDto) {
    this.supply.markDelivered(order.id).subscribe({
      next: () => {
        this.toaster.success('Recepție înregistrată; stocul a crescut.');
        this.refresh();
      },
      error: err => this.toaster.error(err?.error?.error?.message ?? 'Recepția nu a putut fi înregistrată.'),
    });
  }

  run() {
    this.busy = 'run';
    this.supply.run().subscribe({
      next: status => {
        this.busy = null;
        this.status = status;
        this.toaster.info(`Agentul de aprovizionare a rulat: ${status.lastCreated} comenzi noi, ${status.lastAutoSent} trimise automat.`);
        this.refresh();
      },
      error: err => {
        this.busy = null;
        this.toaster.error(err?.error?.error?.message ?? 'Rularea a eșuat.');
      },
    });
  }

  seedDemo() {
    this.busy = 'seed';
    this.supply.seedDemo().subscribe({
      next: status => {
        this.busy = null;
        this.status = status;
        this.toaster.info(`Stoc demo pregătit: ${status.lastCreated} comenzi propuse, ${status.lastAutoSent} trimise automat furnizorului.`);
        this.refresh();
      },
      error: err => {
        this.busy = null;
        this.toaster.error(err?.error?.error?.message ?? 'Stocul demo nu a putut fi pregătit.');
      },
    });
  }

  // --- Evenimente externe ---

  simulateEvent(key: string) {
    this.busy = key;
    this.events.simulate({ scenario: key }).subscribe({
      next: ev => {
        this.busy = null;
        this.selectedEventId = ev.id;
        this.selectedEvent = ev;
        this.toaster.info(`Eveniment „${ev.title}”: ${ev.affectedCount} livrări afectate.`);
        this.refresh();
      },
      error: err => {
        this.busy = null;
        this.toaster.error(err?.error?.error?.message ?? 'Evenimentul nu a putut fi simulat.');
      },
    });
  }

  selectEvent(ev: ExternalEventDto) {
    this.selectedEventId = ev.id;
    this.loadEvent(ev.id);
  }

  private loadEvent(id: string) {
    this.events.get(id).subscribe(ev => {
      if (this.selectedEventId === id) {
        this.selectedEvent = ev;
      }
    });
  }

  notify(ev: ExternalEventDto) {
    this.confirmation
      .warn(`Trimiteți înștiințarea redactată de agent clienților afectați (${ev.affectedCount} livrări)?`, 'Confirmare')
      .subscribe(result => {
        if (result === Confirmation.Status.confirm) {
          this.events.notify(ev.id).subscribe({
            next: updated => {
              this.selectedEvent = updated;
              this.toaster.success(`Înștiințarea a plecat către ${updated.notifiedClients} clienți.`);
              this.refresh();
            },
            error: err => this.toaster.error(err?.error?.error?.message ?? 'Înștiințarea nu a putut fi trimisă.'),
          });
        }
      });
  }

  closeEvent(ev: ExternalEventDto) {
    this.events.close(ev.id).subscribe(updated => {
      this.selectedEvent = updated;
      this.refresh();
    });
  }

  count(state: string): number {
    return this.status?.counts?.[state] ?? 0;
  }

  copy(text?: string) {
    if (text) {
      navigator.clipboard.writeText(text);
      this.toaster.info('Copiat.');
    }
  }
}
