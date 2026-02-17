import { inject, Injectable } from '@angular/core';
import { SignalRService } from './signalr.service';

type NotificationEvent = {
  title: string;
  message?: string;
  type: 'success' | 'error' | 'warning' | 'info';
  timestamp: number;
};

@Injectable({ providedIn: 'root' })
export class NotificationSignalRService {
  private readonly signalR = inject(SignalRService);

  async connect(): Promise<void> {
    await this.signalR.connect();
    this.setupEventHandlers();
  }

  private setupEventHandlers(): void {
    this.signalR.on<NotificationEvent>('Notifications_Received', (data) => {
      alert(`${data.title}: ${data.message || ''}`);
    });
  }
}
