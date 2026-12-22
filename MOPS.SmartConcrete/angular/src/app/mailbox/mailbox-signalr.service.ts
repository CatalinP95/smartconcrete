import { Injectable, NgZone } from '@angular/core';
import { HubConnection } from '@microsoft/signalr';

declare const abp: any;

// Conexiune la ordersHub cu abonare pe nume de eveniment (InboxUpdated, DatabaseUpdated).
// Spre deosebire de OrderSignalrService, init() se poate apela de mai multe ori fără să deschidă conexiuni noi.
@Injectable({ providedIn: 'root' })
export class MailboxSignalrService {
  private connection?: HubConnection;
  private starting?: Promise<void>;
  private listeners = new Map<string, Set<() => void>>();

  constructor(private zone: NgZone) {}

  init(): Promise<void> {
    if (this.starting) {
      return this.starting;
    }
    if (typeof abp === 'undefined' || !abp.signalr) {
      return Promise.reject(new Error('abp.signalr nu este încărcat'));
    }
    this.starting = abp.signalr
      .startConnection(abp.appPath + 'ordersHub', (connection: HubConnection) => {
        this.connection = connection;
        connection.onclose(() => {
          this.connection = undefined;
          this.starting = undefined;
          setTimeout(() => this.init().catch(() => undefined), 5000);
        });
        for (const event of this.listeners.keys()) {
          this.bind(event);
        }
      })
      .then(() => undefined);
    return this.starting;
  }

  on(event: string, callback: () => void): () => void {
    if (!this.listeners.has(event)) {
      this.listeners.set(event, new Set());
      if (this.connection) {
        this.bind(event);
      }
    }
    this.listeners.get(event)!.add(callback);
    return () => this.listeners.get(event)?.delete(callback);
  }

  private bind(event: string): void {
    this.connection!.off(event);
    this.connection!.on(event, () => this.zone.run(() => this.listeners.get(event)?.forEach(cb => cb())));
  }
}
