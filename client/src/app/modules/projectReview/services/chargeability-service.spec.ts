import { TestBed } from '@angular/core/testing';

import { ChargeabilityService } from './chargeability-service';

describe('ChargeabilityService', () => {
  let service: ChargeabilityService;

  beforeEach(() => {
    TestBed.configureTestingModule({});
    service = TestBed.inject(ChargeabilityService);
  });

  it('should be created', () => {
    expect(service).toBeTruthy();
  });
});
