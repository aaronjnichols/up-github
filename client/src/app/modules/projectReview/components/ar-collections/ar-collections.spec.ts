import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute } from '@angular/router';
import { of } from 'rxjs';
import { ArCollections } from './ar-collections';

describe('ArCollections', () => {
  let component: ArCollections;
  let fixture: ComponentFixture<ArCollections>;
  let httpMock: HttpTestingController;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [ArCollections],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideZonelessChangeDetection(),
        {
          provide: ActivatedRoute,
          useValue: {
            url: of([{ path: 'ar-collections' }]),
          },
        },
      ],
    }).compileComponents();

    httpMock = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(ArCollections);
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
    allReq.forEach((req) => req.flush([]));

    expect(component).toBeTruthy();
  });
});
