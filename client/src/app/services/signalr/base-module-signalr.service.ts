import { DestroyRef, inject } from '@angular/core';
import { SignalRService } from './signalr.service';

export abstract class BaseModuleSignalRService {
  protected readonly signalR = inject(SignalRService);
  protected readonly destroyRef = inject(DestroyRef);
  private readonly unsubscribeFns: (() => void)[] = [];

  protected abstract modulePrefix: string;

  constructor() {
    this.destroyRef.onDestroy(() => this.cleanup());
  }

  protected async joinGroup(resourceId: string | number): Promise<void> {
    await this.signalR.connect();
    await this.signalR.send(`${this.modulePrefix}_JoinGroup`, resourceId);
  }

  protected async leaveGroup(resourceId: string | number): Promise<void> {
    await this.signalR.send(`${this.modulePrefix}_LeaveGroup`, resourceId);
  }

  protected on<T>(eventName: string, handler: (data: T) => void): void {
    const fullEventName = `${this.modulePrefix}_${eventName}`;
    const unsubscribe = this.signalR.on<T>(fullEventName, handler);
    this.unsubscribeFns.push(unsubscribe);
  }

  protected async send(methodName: string, ...args: unknown[]): Promise<void> {
    await this.signalR.send(`${this.modulePrefix}_${methodName}`, ...args);
  }

  protected async invoke<T>(methodName: string, ...args: unknown[]): Promise<T> {
    return this.signalR.invoke<T>(`${this.modulePrefix}_${methodName}`, ...args);
  }

  private cleanup(): void {
    this.unsubscribeFns.forEach((fn) => fn());
    this.unsubscribeFns.length = 0;
  }
}
