import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { DeploymentIndexView } from './index';

describe('DeploymentIndexView', () => {
  let fixture: ComponentFixture<DeploymentIndexView>;
  let httpMock: HttpTestingController;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [DeploymentIndexView],
      providers: [
        provideRouter([]),
        provideHttpClient(),
        provideHttpClientTesting(),
        provideZonelessChangeDetection(),
      ],
    }).compileComponents();

    httpMock = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(DeploymentIndexView);
  });

  afterEach(() => {
    httpMock.verify();
  });

  it('renders deployment history in ag-grid table', () => {
    fixture.detectChanges();

    const req = httpMock.expectOne((request) =>
      request.url.includes('/softwaredeployment/history'),
    );
    req.flush([
      {
        id: 1,
        packageId: 'pkg-1',
        packageName: 'Test App',
        packageVersion: '1.0.0',
        computerId: 'comp-1',
        computerName: 'PC-01',
        deploymentStatus: 'Completed',
        createdUtc: 1700000000000,
        createdBy: 'Jane Doe',
        modifiedUtc: 1700000000000,
        modifiedBy: 'Jane Doe',
      },
    ]);

    fixture.detectChanges();

    const table = fixture.nativeElement.querySelector('app-table');
    expect(table).toBeTruthy();
  });
});
