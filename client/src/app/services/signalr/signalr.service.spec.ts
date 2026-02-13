import { TestBed } from '@angular/core/testing';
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
});
