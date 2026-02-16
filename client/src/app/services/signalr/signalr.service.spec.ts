import { TestBed } from '@angular/core/testing';
import { HubConnection, HubConnectionState } from '@microsoft/signalr';
import { vi } from 'vitest';
import { SignalRService } from './signalr.service';

describe('SignalRService', () => {
  let service: SignalRService;

  beforeEach(() => {
    TestBed.configureTestingModule({});
    service = TestBed.inject(SignalRService);
  });

  it('should be created', () => {
    expect(service).toBeTruthy();
  });

  it('should start with disconnected state', () => {
    expect(service.connectionState()).toBe('disconnected');
  });

  it('should report isConnected as false when disconnected', () => {
    expect(service.isConnected()).toBe(false);
  });

  it('should report isReconnecting as false when disconnected', () => {
    expect(service.isReconnecting()).toBe(false);
  });

  it('should await in-flight connect calls', async () => {
    let resolveStart!: () => void;
    const startPromise = new Promise<void>((resolve) => {
      resolveStart = resolve;
    });
    const mockConnection: Partial<HubConnection> = {
      state: HubConnectionState.Disconnected,
      onreconnecting: vi.fn(),
      onreconnected: vi.fn(),
      onclose: vi.fn(),
      start: vi.fn().mockReturnValue(startPromise),
    };

    vi.spyOn(
      service as unknown as { buildConnection: () => HubConnection },
      'buildConnection',
    ).mockReturnValue(mockConnection as HubConnection);

    const firstConnect = service.connect();
    const secondConnect = service.connect();

    expect(mockConnection.start).toHaveBeenCalledTimes(1);
    resolveStart();

    await Promise.all([firstConnect, secondConnect]);
    expect(service.connectionState()).toBe('connected');
  });
});
