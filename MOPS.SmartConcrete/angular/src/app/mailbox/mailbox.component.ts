import { Component, inject, OnDestroy, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { PermissionDirective } from '@abp/ng.core';
import { Confirmation, ConfirmationService, ToasterService } from '@abp/ng.theme.shared';
import { OrderConstraintsService } from '../proxy/order-constraints';
import { OrderConstraintDto } from '../proxy/order-constraints/dtos';
import {
  InboundMessageDetailDto,
  InboundMessageDto,
  MailboxService,
  MailboxStatusDto,
  OutboundMessageDto,
} from '../proxy/mailbox';
import { MailboxSignalrService } from './mailbox-signalr.service';

// Centru de coordonare: inbox procesat de agenți
@Component({
  selector: 'app-mailbox',
  templateUrl: './mailbox.component.html',
  imports: [CommonModule, FormsModule, PermissionDirective],
})
export class MailboxComponent implements OnInit, OnDestroy {
  private mailbox = inject(MailboxService);
  private constraintService = inject(OrderConstraintsService);
  private signalr = inject(MailboxSignalrService);
  private confirmation = inject(ConfirmationService);
  private toaster = inject(ToasterService);

  readonly stateFilters = [
    { value: '', label: 'Toate' },
    { value: 'Nou', label: 'Noi' },
    { value: 'Escaladat', label: 'Escaladate' },
    { value: 'Negociere', label: 'În negociere' },
    { value: 'Procesat', label: 'Procesate' },
    { value: 'Irelevant', label: 'Irelevante' },
    { value: 'Eroare', label: 'Erori' },
  ];
  readonly stateColors: Record<string, string> = {
    Nou: 'bg-primary',
    InLucru: 'bg-info text-dark',
    Procesat: 'bg-success',
    Escaladat: 'bg-warning text-dark',
    Negociere: 'bg-secondary',
    Irelevant: 'bg-light text-dark border',
    Eroare: 'bg-danger',
  };
  readonly stateLabels: Record<string, string> = {
    Nou: 'Nou',
    InLucru: 'În lucru',
    Procesat: 'Aplicat automat',
    Escaladat: 'Așteaptă dispecerul',
    Negociere: 'În negociere cu clientul',
    Irelevant: 'Irelevant',
    Eroare: 'Eroare',
  };
  readonly typeLabels: Record<string, string> = {
    amanare: 'Amânare',
    modificare_volum: 'Modificare volum',
    anulare: 'Anulare',
    restrictie: 'Restricție',
    confirmare: 'Confirmare',
    risc: 'Risc',
  };
  readonly typeColors: Record<string, string> = {
    amanare: 'bg-warning text-dark',
    modificare_volum: 'bg-info text-dark',
    anulare: 'bg-danger',
    restrictie: 'bg-secondary',
    confirmare: 'bg-success',
    risc: 'bg-danger',
  };
  // auto / negotiate / escalate
  readonly decisionColors: Record<string, string> = {
    auto: 'bg-success',
    negotiate: 'bg-secondary',
    escalate: 'bg-warning text-dark',
  };
  readonly decisionIcons: Record<string, string> = {
    auto: 'fa-bolt',
    negotiate: 'fa-comments',
    escalate: 'fa-user-clock',
  };
  readonly decisionLabels: Record<string, string> = {
    auto: 'aplicare automată',
    negotiate: 'negociere cu clientul',
    escalate: 'escaladată',
  };
  readonly channelIcons: Record<string, string> = {
    email: 'fa-envelope',
    sms: 'fa-sms',
    simulator: 'fa-flask',
    manual: 'fa-keyboard',
  };

  status: MailboxStatusDto | null = null;
  messages: InboundMessageDto[] = [];
  outbox: OutboundMessageDto[] = [];
  selected: InboundMessageDetailDto | null = null;
  selectedId: string | null = null;
  stateFilter = '';
  tab: 'inbox' | 'outbox' = 'inbox';
  simulating: string | null = null;
  autoplay = false;
  loadingDetail = false;

  private unsubscribe: Array<() => void> = [];
  private timer?: ReturnType<typeof setInterval>;

  ngOnInit() {
    this.refresh();
    this.signalr.init().catch(() => undefined);
    this.unsubscribe.push(this.signalr.on('InboxUpdated', () => this.refresh()));
    this.unsubscribe.push(this.signalr.on('DatabaseUpdated', () => this.refresh()));
    // Plasă de siguranță dacă SignalR nu e disponibil.
    this.timer = setInterval(() => this.refresh(), 10000);
  }

  ngOnDestroy() {
    this.unsubscribe.forEach(fn => fn());
    if (this.timer) {
      clearInterval(this.timer);
    }
    this.autoplay = false;
  }

  refresh() {
    this.mailbox.getStatus().subscribe(status => (this.status = status));
    this.mailbox.getInbound({ stateFilter: this.stateFilter || undefined, maxResultCount: 100 }).subscribe(list => {
      this.messages = list;
      if (this.selectedId && !list.some(m => m.id === this.selectedId) && this.stateFilter) {
        return;
      }
      if (!this.selectedId && list.length > 0) {
        this.select(list[0]);
      } else if (this.selectedId) {
        this.loadDetail(this.selectedId);
      }
    });
    if (this.tab === 'outbox') {
      this.mailbox.getOutbound().subscribe(list => (this.outbox = list));
    }
  }

  setFilter(value: string) {
    this.stateFilter = value;
    this.refresh();
  }

  setTab(tab: 'inbox' | 'outbox') {
    this.tab = tab;
    if (tab === 'outbox') {
      this.mailbox.getOutbound().subscribe(list => (this.outbox = list));
    }
  }

  select(message: InboundMessageDto) {
    this.selectedId = message.id;
    this.loadDetail(message.id);
  }

  private loadDetail(id: string) {
    this.loadingDetail = true;
    this.mailbox.get(id).subscribe({
      next: detail => {
        this.loadingDetail = false;
        if (this.selectedId === id) {
          this.selected = detail;
        }
      },
      error: () => (this.loadingDetail = false),
    });
  }

  simulate(key: string) {
    if (this.simulating) {
      return;
    }
    this.simulating = key;
    this.mailbox.simulate({ scenario: key }).subscribe({
      next: message => {
        this.simulating = null;
        this.toaster.info(`Email sosit de la ${message.fromName}: „${message.subject}”. Agenții îl preiau în câteva secunde.`);
        this.stateFilter = '';
        this.selectedId = message.id;
        this.refresh();
      },
      error: err => {
        this.simulating = null;
        this.toaster.error(err?.error?.error?.message ?? 'Scenariul nu a putut fi creat.');
      },
    });
  }

  // rulează scenariile pe rând
  async runAll() {
    if (this.autoplay || !this.status) {
      return;
    }
    this.autoplay = true;
    const order = ['amanare', 'doua_schimbari', 'negociere', 'acceptare', 'restrictie', 'confirmare', 'expeditor_necunoscut', 'anulare', 'irelevant'];
    for (const key of order) {
      if (!this.autoplay) {
        break;
      }
      const message = await this.mailbox.simulate({ scenario: key }).toPromise().catch(() => null);
      if (!message) {
        continue;
      }
      this.selectedId = message.id;
      this.refresh();
      await this.waitUntilProcessed(message.id);
    }
    this.autoplay = false;
    this.refresh();
  }

  stopAll() {
    this.autoplay = false;
  }

  private async waitUntilProcessed(id: string) {
    for (let i = 0; i < 40 && this.autoplay; i++) {
      await new Promise(resolve => setTimeout(resolve, 3000));
      const detail = await this.mailbox.get(id).toPromise().catch(() => null);
      if (detail && detail.state !== 'Nou' && detail.state !== 'InLucru') {
        this.selected = detail;
        this.refresh();
        await new Promise(resolve => setTimeout(resolve, 4000));
        return;
      }
    }
  }

  reprocess(message: InboundMessageDto) {
    this.mailbox.reprocess(message.id).subscribe(() => this.refresh());
  }

  apply(row: OrderConstraintDto) {
    this.confirmation
      .warn(`Aplicați „${this.typeLabels[row.type] ?? row.type}” pe comanda ${row.orderCode}?`, 'Confirmare')
      .subscribe(result => {
        if (result === Confirmation.Status.confirm) {
          this.constraintService.apply(row.id).subscribe(() => {
            this.toaster.success('Comanda a fost actualizată.');
            this.refresh();
          });
        }
      });
  }

  reject(row: OrderConstraintDto) {
    this.constraintService.reject(row.id).subscribe(() => this.refresh());
  }

  canApply(row: OrderConstraintDto): boolean {
    if (!row.orderId) {
      return false;
    }
    if (row.type === 'amanare') {
      return !!row.proposedDate || !!row.proposedTime;
    }
    if (row.type === 'modificare_volum') {
      return (row.proposedVolume ?? 0) > 0;
    }
    return true;
  }

  copy(text?: string) {
    if (text) {
      navigator.clipboard.writeText(text);
      this.toaster.info('Copiat.');
    }
  }

  count(state: string): number {
    return this.status?.counts?.[state] ?? 0;
  }

  smtpCommand(): string {
    return 'python send_email.py --scenario amanare --code DEMO-A --client "Beta Construct"';
  }
}
