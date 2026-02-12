import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { environment } from 'environments/environment';
import { UserSearchResult } from '../viewmodels/task';
import { UserSearchService } from './user-search-service';

describe('UserSearchService', () => {
  let service: UserSearchService;
  let httpMock: HttpTestingController;
  const apiUrl = `${environment.apiUrl}/task-tracker/users/search`;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [UserSearchService, provideHttpClient(), provideHttpClientTesting()],
    });
    service = TestBed.inject(UserSearchService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
  });

  it('should be created', () => {
    expect(service).toBeTruthy();
  });

  it('should search users', () => {
    const mockResults: UserSearchResult[] = [
      { id: 'user-1', email: 'test@example.com', displayName: 'Test User' },
    ];

    service.searchUsers('test').subscribe((results) => {
      expect(results).toEqual(mockResults);
    });

    const req = httpMock.expectOne((r) => r.url === apiUrl && r.params.get('query') === 'test');
    expect(req.request.method).toBe('GET');
    req.flush(mockResults);
  });
});
