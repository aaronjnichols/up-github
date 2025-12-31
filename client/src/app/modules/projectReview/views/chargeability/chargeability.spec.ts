import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { ChargeabilityView } from './chargeability';

describe('ChargeabilityView', () => {
  let component: ChargeabilityView;
  let fixture: ComponentFixture<ChargeabilityView>;
  let httpMock: HttpTestingController;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [ChargeabilityView],
      providers: [
        provideRouter([]),
        provideHttpClient(),
        provideHttpClientTesting(),
        provideZonelessChangeDetection(),
      ],
    }).compileComponents();

    httpMock = TestBed.inject<HttpTestingController>(HttpTestingController);
    fixture = TestBed.createComponent(ChargeabilityView);
    component = fixture.componentInstance;
  });

  afterEach(() => {
    const openRequests = httpMock.match(() => true);
    openRequests.forEach((req) => req.flush([]));
    httpMock.verify();
  });

  it('should create', () => {
    fixture.detectChanges();

    const allReq = httpMock.match(() => true);
    allReq.forEach((req) => {
      if (req.request.url.includes('/employees/me')) {
        req.flush('12345');
      } else {
        req.flush([]);
      }
    });

    expect(component).toBeTruthy();
  });
});
