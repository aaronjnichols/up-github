import { TestBed } from '@angular/core/testing';

import { provideZonelessChangeDetection } from '@angular/core';
import { ElementIdService } from 'app/services/element-id-service';

describe('ElementIdService', () => {
  let service: ElementIdService;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideZonelessChangeDetection()],
    });
    service = TestBed.inject(ElementIdService);
  });

  it('should be created', () => {
    expect(service).toBeTruthy();
  });
});
