import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Projects } from './projects';

describe('Projects', () => {
  let component: Projects;
  let fixture: ComponentFixture<Projects>;
  let httpMock: HttpTestingController;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [Projects],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideZonelessChangeDetection(),
      ],
    }).compileComponents();

    httpMock = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(Projects);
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
