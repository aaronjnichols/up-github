import { computed, Injectable, signal } from '@angular/core';
import {
  HubConnection,
  HubConnectionBuilder,
  HubConnectionState,
  LogLevel,
} from '@microsoft/signalr';
import { environment } from 'environments/environment';

export type ConnectionState = 'disconnected' | 'connecting' | 'connected' | 'reconnecting';

@Injectable({ providedIn: 'root' })
export class SignalRService {
  private connection: HubConnection | null = null;
  private connectingPromise: Promise<void> | null = null;
  private readonly eventHandlers = new Map<string, Set<(data: unknown) => void>>();
  private reconnectAttempts = 0;
  private readonly maxReconnectAttempts = 10;

  readonly connectionState = signal<ConnectionState>('disconnected');
  readonly isConnected = computed(() => this.connectionState() === 'connected');
  readonly isReconnecting = computed(() => this.connectionState() === 'reconnecting');

  async connect(): Promise<void> {
    if (this.connection?.state === HubConnectionState.Connected) {
      return;
    }

    if (this.connectingPromise) {
      await this.connectingPromise;
      return;
    }

    this.connectingPromise = this.startConnection();
    try {
      await this.connectingPromise;
    } finally {
      this.connectingPromise = null;
    }
  }

  private async startConnection(): Promise<void> {
    this.connectionState.set('connecting');
    this.connection = this.buildConnection();
    this.setupConnectionHandlers();
    try {
      await this.connection.start();
      this.connectionState.set('connected');
      this.reconnectAttempts = 0;
    } catch (error) {
      this.connectionState.set('disconnected');
      console.error('SignalR connection failed:', error);
      throw error;
    }
  }

  private buildConnection(): HubConnection {
    return new HubConnectionBuilder()
      .withUrl(`${environment.apiUrl}/hubs/main`, {
        withCredentials: true,
      })
      .withAutomaticReconnect({
        nextRetryDelayInMilliseconds: (retryContext) => {
          this.reconnectAttempts = retryContext.previousRetryCount;
          if (retryContext.previousRetryCount >= this.maxReconnectAttempts) {
            return null;
          }
          return Math.min(1000 * Math.pow(2, retryContext.previousRetryCount), 30000);
        },
      })
      .configureLogging(LogLevel.Information)
      .build();
  }

  async disconnect(): Promise<void> {
    if (this.connection) {
      await this.connection.stop();
      this.connection = null;
      this.connectionState.set('disconnected');
    }
  }

  on<T>(event: string, handler: (data: T) => void): () => void {
    if (!this.eventHandlers.has(event)) {
      this.eventHandlers.set(event, new Set());
      this.connection?.on(event, (data: unknown) => {
        this.eventHandlers.get(event)?.forEach((h) => h(data));
      });
    }

    const handlers = this.eventHandlers.get(event)!;
    const wrappedHandler = handler as (data: unknown) => void;
    handlers.add(wrappedHandler);

    return () => {
      handlers.delete(wrappedHandler);
      if (handlers.size === 0) {
        this.eventHandlers.delete(event);
        this.connection?.off(event);
      }
    };
  }

  async invoke<T>(method: string, ...args: unknown[]): Promise<T> {
    if (!this.connection || this.connection.state !== HubConnectionState.Connected) {
      throw new Error('SignalR connection is not established');
    }
    return this.connection.invoke<T>(method, ...args);
  }

  async send(method: string, ...args: unknown[]): Promise<void> {
    if (!this.connection || this.connection.state !== HubConnectionState.Connected) {
      throw new Error('SignalR connection is not established');
    }
    return this.connection.send(method, ...args);
  }

  private setupConnectionHandlers(): void {
    if (!this.connection) return;

    this.connection.onreconnecting(() => {
      this.connectionState.set('reconnecting');
    });

    this.connection.onreconnected(() => {
      this.connectionState.set('connected');
      this.reconnectAttempts = 0;
    });

    this.connection.onclose(() => {
      this.connectionState.set('disconnected');
    });
  }
}
