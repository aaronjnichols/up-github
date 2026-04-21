import { provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { UserSearchService } from 'app/services/user-search/user-search.service';
import { of } from 'rxjs';
import { vi } from 'vitest';
import { CustomFieldInput } from './custom-field-input';

type CustomFieldInputTestApi = {
  hasError: () => boolean;
  onEmployeeSelected: (user: {
    id: string;
    email: string;
    displayName: string;
    jobTitle?: string;
    department?: string;
    officeLocation?: string;
    photoUrl?: string;
  }) => void;
  clearEmployeeSelection: () => void;
};

describe('CustomFieldInput', () => {
  let component: CustomFieldInput;
  let fixture: ComponentFixture<CustomFieldInput>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [CustomFieldInput],
      providers: [
        provideZonelessChangeDetection(),
        {
          provide: UserSearchService,
          useValue: {
            searchUsers: vi.fn(() => of([])),
          },
        },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(CustomFieldInput);
    component = fixture.componentInstance;
  });

  it('should emit normalized date values for Date fields', () => {
    const emitSpy = vi.spyOn(component.valueChange, 'emit');
    fixture.componentRef.setInput('field', {
      id: 7,
      projectId: null,
      label: 'Target Date',
      fieldType: 'Date',
      isRequired: false,
      displayOrder: 0,
      options: [],
      createdUtc: Date.now(),
      createdBy: 'Owner User',
    });
    fixture.detectChanges();

    const input = fixture.nativeElement.querySelector('input[type="date"]') as HTMLInputElement;
    input.value = '2026-05-01';
    input.dispatchEvent(new Event('input'));

    expect(emitSpy).toHaveBeenCalledWith({
      customFieldDefinitionId: 7,
      dateValue: '2026-05-01',
    });
  });

  it('should report a validation error when a required Date field is empty and touched', () => {
    fixture.componentRef.setInput('field', {
      id: 8,
      projectId: null,
      label: 'Required Date',
      fieldType: 'Date',
      isRequired: true,
      displayOrder: 0,
      options: [],
      createdUtc: Date.now(),
      createdBy: 'Owner User',
    });
    fixture.componentRef.setInput('touched', true);
    fixture.detectChanges();

    expect((component as unknown as CustomFieldInputTestApi).hasError()).toBe(true);
  });

  it('should emit selected employee values for Employee fields', () => {
    const emitSpy = vi.spyOn(component.valueChange, 'emit');
    fixture.componentRef.setInput('field', {
      id: 9,
      projectId: null,
      label: 'Employee',
      fieldType: 'Employee',
      isRequired: false,
      displayOrder: 0,
      options: [],
      createdUtc: Date.now(),
      createdBy: 'Owner User',
    });
    fixture.detectChanges();

    (component as unknown as CustomFieldInputTestApi).onEmployeeSelected({
      id: 'employee-1',
      email: 'employee@atwell.com',
      displayName: 'Employee User',
      photoUrl: '/task-tracker/users/employee-1/photo',
    });

    expect(emitSpy).toHaveBeenCalledWith({
      customFieldDefinitionId: 9,
      employeeValue: {
        id: 'employee-1',
        email: 'employee@atwell.com',
        displayName: 'Employee User',
        jobTitle: undefined,
        department: undefined,
        officeLocation: undefined,
        photoUrl: '/task-tracker/users/employee-1/photo',
      },
    });
    expect(fixture.nativeElement.querySelector('app-single-user-picker')).not.toBeNull();
  });

  it('should clear employee selections for Employee fields', () => {
    const emitSpy = vi.spyOn(component.valueChange, 'emit');
    fixture.componentRef.setInput('field', {
      id: 10,
      projectId: null,
      label: 'Employee',
      fieldType: 'Employee',
      isRequired: false,
      displayOrder: 0,
      options: [],
      createdUtc: Date.now(),
      createdBy: 'Owner User',
    });
    fixture.componentRef.setInput('value', {
      customFieldDefinitionId: 10,
      employeeValue: {
        id: 'employee-1',
        email: 'employee@atwell.com',
        displayName: 'Employee User',
      },
    });
    fixture.detectChanges();

    (component as unknown as CustomFieldInputTestApi).clearEmployeeSelection();

    expect(emitSpy).toHaveBeenCalledWith({
      customFieldDefinitionId: 10,
    });
  });

  it('should render the requestor-style close button for selected Employee fields', () => {
    fixture.componentRef.setInput('field', {
      id: 11,
      projectId: null,
      label: 'Employee',
      fieldType: 'Employee',
      isRequired: false,
      displayOrder: 0,
      options: [],
      createdUtc: Date.now(),
      createdBy: 'Owner User',
    });
    fixture.componentRef.setInput('value', {
      customFieldDefinitionId: 11,
      employeeValue: {
        id: 'employee-1',
        email: 'employee@atwell.com',
        displayName: 'Employee User',
      },
    });
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).not.toContain('Clear');
    expect(fixture.nativeElement.querySelector('app-single-user-picker')).not.toBeNull();
    expect(fixture.nativeElement.querySelector('button app-icon')).not.toBeNull();
  });
});
