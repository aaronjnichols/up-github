import { CdkDragDrop } from '@angular/cdk/drag-drop';
import { provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { vi } from 'vitest';
import { CustomFieldDefinition } from '../../viewmodels/custom-field';
import { CustomFieldManager } from './custom-field-manager';

describe('CustomFieldManager', () => {
  let component: CustomFieldManager;
  let fixture: ComponentFixture<CustomFieldManager>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [CustomFieldManager],
      providers: [provideZonelessChangeDetection()],
    }).compileComponents();

    fixture = TestBed.createComponent(CustomFieldManager);
    component = fixture.componentInstance;
    fixture.componentRef.setInput('fields', []);
    fixture.componentRef.setInput('isAdmin', true);
    fixture.detectChanges();
  });

  it('should create Date fields', () => {
    const emitSpy = vi.spyOn(component.fieldCreated, 'emit');

    component['fieldForm'].patchValue({
      label: 'Target Date',
      description: 'Track the target date',
      fieldType: 'Date',
      isRequired: true,
      displayOrder: 0,
    });

    component['onSubmit']();

    expect(emitSpy).toHaveBeenCalledWith({
      projectId: null,
      label: 'Target Date',
      description: 'Track the target date',
      fieldType: 'Date',
      isRequired: true,
      displayOrder: 0,
      options: [],
    });
  });

  it('should create Employee fields', () => {
    const emitSpy = vi.spyOn(component.fieldCreated, 'emit');

    component['fieldForm'].patchValue({
      label: 'Account Manager',
      description: 'Employee responsible for the account',
      fieldType: 'Employee',
      isRequired: true,
      displayOrder: 0,
    });

    component['onSubmit']();

    expect(emitSpy).toHaveBeenCalledWith({
      projectId: null,
      label: 'Account Manager',
      description: 'Employee responsible for the account',
      fieldType: 'Employee',
      isRequired: true,
      displayOrder: 0,
      options: [],
    });
  });

  it('should emit reordered field ids when fields are dragged', () => {
    const emitSpy = vi.spyOn(component.fieldsReordered, 'emit');
    const fields = [
      createField({ id: 1, label: 'Info', displayOrder: 0 }),
      createField({ id: 2, label: 'Other Info', displayOrder: 1 }),
    ];
    component['orderedFields'].set(fields);

    component['onDrop']({
      previousIndex: 0,
      currentIndex: 1,
    } as CdkDragDrop<CustomFieldDefinition[]>);

    expect(emitSpy).toHaveBeenCalledWith([2, 1]);
    expect(component['orderedFields']().map((field) => field.id)).toEqual([2, 1]);
  });
});

function createField(overrides: Partial<CustomFieldDefinition>): CustomFieldDefinition {
  return {
    id: 1,
    projectId: 42,
    label: 'Field',
    description: '',
    fieldType: 'Text',
    isRequired: false,
    displayOrder: 0,
    options: [],
    createdUtc: 0,
    createdBy: 'tester',
    ...overrides,
  };
}
