import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideZonelessChangeDetection } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { DueDiligenceAoiSearchService } from 'app/modules/dueDiligence/services/due-diligence-aoi-search.service';
import { environment } from 'environments/environment';

describe('DueDiligenceAoiSearchService', () => {
  let service: DueDiligenceAoiSearchService;
  let httpMock: HttpTestingController;
  const expectedUrl = `${environment.apiUrl}/duediligence/aoi-search`;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideZonelessChangeDetection(),
        DueDiligenceAoiSearchService,
      ],
    });

    service = TestBed.inject(DueDiligenceAoiSearchService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
  });

  it('should be created', () => {
    expect(service).toBeTruthy();
  });

  it('search should call the AOI search endpoint with the query parameter', () => {
    service.search('1600 Pennsylvania Ave').subscribe();

    const req = httpMock.expectOne(
      `${expectedUrl}?query=${encodeURIComponent('1600 Pennsylvania Ave')}`,
    );
    expect(req.request.method).toBe('GET');
    req.flush([]);
  });
});
