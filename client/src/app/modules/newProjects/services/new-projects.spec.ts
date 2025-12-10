import { TestBed } from '@angular/core/testing';

import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideZonelessChangeDetection } from '@angular/core';
import { NewProjectsService } from 'app/modules/newProjects/services/new-projects';
import { endOfWeek, startOfWeek } from 'date-fns';
import { environment } from 'environments/environment';

describe('NewProjectsService', () => {
  let service: NewProjectsService;
  let httpTestingController: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideZonelessChangeDetection(),
        NewProjectsService,
      ],
    });
    service = TestBed.inject(NewProjectsService);
    httpTestingController = TestBed.inject(HttpTestingController);
  });

  it('should be created', () => {
    expect(service).toBeTruthy();
  });

  it('should call the correct url', () => {
    const startDate = startOfWeek(new Date());
    const endDate = endOfWeek(new Date());
    service.getProjectSummariesForDateRange(startDate, endDate).subscribe();

    const req = httpTestingController.expectOne(
      `${environment.apiUrl}/new-projects?startDate=${startDate.getTime()}&endDate=${endDate.getTime()}`,
    );
    expect(req.request.method).toEqual('GET');
    req.flush([]);
  });
});
