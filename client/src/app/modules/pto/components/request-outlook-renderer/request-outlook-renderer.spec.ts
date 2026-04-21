import { ComponentFixture, TestBed } from '@angular/core/testing';

import { provideZonelessChangeDetection } from '@angular/core';
import { RequestOutlookRenderer } from 'app/modules/pto/components/request-outlook-renderer/request-outlook-renderer';
import { RequestsService } from 'app/modules/pto/services/requests-service/requests-service';
import { PTORequest } from 'app/modules/pto/viewmodels/pto-request';
import { of } from 'rxjs';
import { vi } from 'vitest';

describe('RequestOutlookRenderer', () => {
  let component: RequestOutlookRenderer;
  let fixture: ComponentFixture<RequestOutlookRenderer>;
  let requestsServiceSpy: {
    addAttendeeToEvent: ReturnType<typeof vi.fn>;
  };
  const request: PTORequest = {
    id: 99,
    employeeNumber: '12345',
    firstName: 'Test',
    lastName: 'User',
    email: 'test.user@atwell.com',
    supervisorNumber: '67890',
    supervisorFirstName: 'Supervisor',
    supervisorLastName: 'User',
    requestDate: 1735689600000,
    startDate: 1735776000000,
    endDate: 1735862400000,
    totalHours: 8,
    employeeNotes: 'note',
    isApproved: true,
    approvedBy: 'Manager User',
    approvedDate: 1735603200000,
    approvedNotes: 'Approved',
    isDeleted: false,
    deletedBy: null,
    deletedDate: null,
    deletedNotes: null,
  };

  beforeEach(async () => {
    requestsServiceSpy = {
      addAttendeeToEvent: vi.fn().mockReturnValue(of({})),
    };

    await TestBed.configureTestingModule({
      imports: [RequestOutlookRenderer],
      providers: [
        provideZonelessChangeDetection(),
        {
          provide: RequestsService,
          useValue: requestsServiceSpy as unknown as RequestsService,
        },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(RequestOutlookRenderer);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('should call add attendee service when add attendee is clicked', () => {
    component.addAttendee(request);

    expect(requestsServiceSpy.addAttendeeToEvent).toHaveBeenCalledWith(request);
  });

  it('should invoke delete callback when delete is clicked', () => {
    const onDelete = vi.fn();
    component.agInit({
      canDelete: () => true,
      data: request,
      node: { rowPinned: undefined },
      onDelete,
    } as never);

    component.delete();

    expect(onDelete).toHaveBeenCalledWith(request);
  });

  it('should not invoke delete callback when current user cannot delete request', () => {
    const onDelete = vi.fn();
    component.agInit({
      canDelete: () => false,
      data: request,
      node: { rowPinned: undefined },
      onDelete,
    } as never);

    component.delete();

    expect(onDelete).not.toHaveBeenCalled();
  });
});
