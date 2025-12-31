import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { ProjectsView } from './projects';

describe('ProjectsView', () => {
  let component: ProjectsView;
  let fixture: ComponentFixture<ProjectsView>;
  let httpMock: HttpTestingController;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [ProjectsView],
      providers: [
        provideRouter([]),
        provideHttpClient(),
        provideHttpClientTesting(),
        provideZonelessChangeDetection(),
      ],
    }).compileComponents();

    httpMock = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(ProjectsView);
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
