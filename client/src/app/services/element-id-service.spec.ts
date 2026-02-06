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

  it('should generate a valid CSS selector id', () => {
    for (let i = 0; i < 100; i++) {
      const id = service.generateId();
      expect(id).toMatch(/^[a-z]/);
      expect(() => document.querySelector(`#${id}`)).not.toThrow();
    }
  });
});
