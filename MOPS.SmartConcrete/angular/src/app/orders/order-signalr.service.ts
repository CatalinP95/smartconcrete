import { Injectable, Injector, NgZone } from '@angular/core';
import { HubConnection } from '@microsoft/signalr';

// ✅ declarăm abp ca global
declare const abp: any;

@Injectable({
  providedIn: 'root'
})
export class OrderSignalrService {
  private hubConnection: HubConnection;

  constructor(private injector: Injector, private _zone: NgZone) {}

  /**
   * Adaugă listener pentru DatabaseUpdated
   */
  addDatabaseUpdatedListener(callback: () => void): void {
    if (!this.hubConnection) {
      console.error('HubConnection not initialized.');
      return;
    }

    this.hubConnection.off('DatabaseUpdated');
    this.hubConnection.on('DatabaseUpdated', () => {
      this._zone.run(() => {
        console.log('📡 DatabaseUpdated event received via SignalR');
        callback();
      });
    });

    console.log('✅ DatabaseUpdated listener added.');
  }

  /**
   * Inițializează conexiunea SignalR la /ordersHub
   */
  init(): void {
    if (typeof abp === 'undefined' || !abp.signalr) {
      console.error('⚠️ ABP SignalR not found. Ensure abp.signalr.js is loaded.');
      return;
    }

    abp.signalr
      .startConnection(abp.appPath + 'ordersHub', (connection: HubConnection) => {
        console.log('🌐 Connecting to hub:', abp.appPath + 'ordersHub');
        this.configureConnection(connection);
      })
      .then(() => {
        console.log('✅ SignalR connected successfully.');
      })
      .catch((error: any) => {
        console.error('❌ SignalR connection error:', error);
      });
  }

  /**
   * Reconectare automată
   */
  private configureConnection(connection: HubConnection): void {
    let reconnectTime = 5000;
    let tries = 1;
    const maxTries = 8;

    const start = (): Promise<void> => {
      return new Promise((resolve, reject) => {
        if (tries > maxTries) {
          reject(new Error('Maximum reconnection attempts reached.'));
        } else {
          connection
            .start()
            .then(() => {
              reconnectTime = 5000;
              tries = 1;
              resolve();
            })
            .catch(() => {
              setTimeout(() => {
                reconnectTime *= 2;
                tries += 1;
                start().then(resolve).catch(reject);
              }, reconnectTime);
            });
        }
      });
    };

    connection.onclose(() => {
      console.warn('⚠️ SignalR connection lost. Attempting reconnection...');
      start().catch((error) => {
        console.error('❌ Reconnection failed:', error.message);
      });
    });

    this.hubConnection = connection;
  }

  /**
   * Închide conexiunea
   */
  disconnect(): void {
    if (this.hubConnection) {
      this.hubConnection
        .stop()
        .then(() => {
          console.log('🔌 SignalR connection stopped.');
        })
        .catch((error) => {
          console.error('❌ Error stopping SignalR connection:', error);
        });
    }
  }
}