import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { environment } from 'environments/environment';
import { VisionEmployeeHierarchyEntry } from '../viewmodels/task';
import { VisionService } from './vision-service';

describe('VisionService', () => {
  let service: VisionService;
  let httpMock: HttpTestingController;
  const apiUrl = `${environment.apiUrl}/task-tracker/vision`;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [VisionService, provideHttpClient(), provideHttpClientTesting()],
    });
    service = TestBed.inject(VisionService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
  });

  it('should be created', () => {
    expect(service).toBeTruthy();
  });

  it('should get hierarchy', () => {
    const mockHierarchy: VisionEmployeeHierarchyEntry[] = [
      {
        employeeNumber: '123',
        firstName: 'Taylor',
        lastName: 'Nguyen',
        homeCompany: 'ATW',
        supervisorEmployeeNumber: '456',
        supervisorFirstName: 'Jordan',
        supervisorLastName: 'Lee',
        hierarchyLevel: 0,
      },
    ];

    service.getHierarchy().subscribe((hierarchy) => {
      expect(hierarchy).toEqual(mockHierarchy);
    });

    const req = httpMock.expectOne(`${apiUrl}/hierarchy`);
    expect(req.request.method).toBe('GET');
    req.flush(mockHierarchy);
  });
});
