import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { provideZonelessChangeDetection } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { RequestsService } from 'app/modules/pto/services/requests-service/requests-service';

describe('RequestsService', () => {
  let service: RequestsService;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideZonelessChangeDetection(),
      ],
    });
    service = TestBed.inject(RequestsService);
  });

  it('should create', () => {
    expect(service).toBeTruthy();
  });
});
