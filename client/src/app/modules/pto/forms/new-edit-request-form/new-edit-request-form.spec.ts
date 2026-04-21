import { provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';

import { ToastService } from 'app/components/toast/toast.service';
import { NewEditRequestForm } from 'app/modules/pto/forms/new-edit-request-form/new-edit-request-form';
import { RequestsService } from 'app/modules/pto/services/requests-service/requests-service';
import { Store } from 'app/modules/pto/services/store';
import { of } from 'rxjs';
import { vi } from 'vitest';

describe('NewEditRequestForm', () => {
  let component: NewEditRequestForm;
  let fixture: ComponentFixture<NewEditRequestForm>;
  let requestsServiceSpy: {
    addPTORequest: ReturnType<typeof vi.fn>;
    getAttachmentsById: ReturnType<typeof vi.fn>;
    updatePTORequest: ReturnType<typeof vi.fn>;
  };
  let storeSpy: {
    addNewRequest: ReturnType<typeof vi.fn>;
    currentEmployee: ReturnType<typeof vi.fn>;
    updateRequest: ReturnType<typeof vi.fn>;
  };
  let toastServiceSpy: {
    error: ReturnType<typeof vi.fn>;
    success: ReturnType<typeof vi.fn>;
  };

  beforeEach(async () => {
    requestsServiceSpy = {
      addPTORequest: vi.fn().mockReturnValue(
        of({
          id: 7,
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
          isApproved: false,
          approvedBy: null,
          approvedDate: null,
          approvedNotes: null,
          isDeleted: false,
          deletedBy: null,
          deletedDate: null,
          deletedNotes: null,
        }),
      ),
      getAttachmentsById: vi.fn().mockReturnValue(of([])),
      updatePTORequest: vi.fn().mockReturnValue(of({})),
    };
    storeSpy = {
      addNewRequest: vi.fn(),
      currentEmployee: vi.fn(() => ({
        employeeNumber: '12345',
        firstName: 'Test',
        lastName: 'User',
        email: 'test.user@atwell.com',
        supervisorNumber: '67890',
        supervisorFirstName: 'Supervisor',
        supervisorLastName: 'User',
      })),
      updateRequest: vi.fn(),
    };
    toastServiceSpy = {
      error: vi.fn(),
      success: vi.fn(),
    };

    await TestBed.configureTestingModule({
      imports: [NewEditRequestForm],
      providers: [
        provideZonelessChangeDetection(),
        { provide: RequestsService, useValue: requestsServiceSpy as unknown as RequestsService },
        { provide: Store, useValue: storeSpy as unknown as Store },
        { provide: ToastService, useValue: toastServiceSpy as unknown as ToastService },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(NewEditRequestForm);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('should default create outlook event to true', () => {
    const createOutlookEventCheckbox = fixture.nativeElement.querySelector(
      'input[type="checkbox"]',
    ) as HTMLInputElement;

    expect(component.ptoRequestForm.controls.createOutlookEvent.value).toBe(true);
    expect(createOutlookEventCheckbox.checked).toBe(true);
  });

  it('should submit with createOutlookEvent false when unchecked', () => {
    component.ptoRequestForm.controls.createOutlookEvent.setValue(false);

    component.submitRequestForm();

    expect(requestsServiceSpy.addPTORequest).toHaveBeenCalledTimes(1);
    expect(requestsServiceSpy.addPTORequest.mock.calls[0][2]).toBe(false);
  });

  it('should not submit when start date is invalid', () => {
    component.formDatesChanged({
      start: Number.NaN,
      end: Date.now(),
      startTime: '08:00',
      endTime: '17:00',
    });

    component.submitRequestForm();

    expect(requestsServiceSpy.addPTORequest).not.toHaveBeenCalled();
  });
});
