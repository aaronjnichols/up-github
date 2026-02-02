import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute } from '@angular/router';
import { of } from 'rxjs';
import { Chargeability } from './chargeability';

describe('Chargeability', () => {
  let component: Chargeability;
  let fixture: ComponentFixture<Chargeability>;
  let httpMock: HttpTestingController;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [Chargeability],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideZonelessChangeDetection(),
        {
          provide: ActivatedRoute,
          useValue: {
            url: of([{ path: 'chargeability' }]),
          },
        },
      ],
    }).compileComponents();

    httpMock = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(Chargeability);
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
