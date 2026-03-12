import { provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { vi } from 'vitest';
import { StatusDefinition } from '../../viewmodels/task';
import { StatusManager } from './status-manager';

describe('StatusManager', () => {
  let component: StatusManager;
  let fixture: ComponentFixture<StatusManager>;

  const statuses: StatusDefinition[] = [
    {
      id: 1,
      name: 'To Do',
      color: '#64748b',
      sortOrder: 0,
      isSystem: false,
    },
    {
      id: 2,
      name: 'Completed',
      color: '#22c55e',
      sortOrder: 1,
      isSystem: true,
    },
  ];

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [StatusManager],
      providers: [provideZonelessChangeDetection()],
    }).compileComponents();

    fixture = TestBed.createComponent(StatusManager);
    component = fixture.componentInstance;
    fixture.componentRef.setInput('statuses', statuses);
    fixture.componentRef.setInput('isAdmin', true);
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('should populate the shared form when editing a status', () => {
    (component as unknown as { startEdit: (status: StatusDefinition) => void }).startEdit(
      statuses[0],
    );
    fixture.detectChanges();

    expect((component as unknown as { editingId: () => number | null }).editingId()).toBe(1);
    expect(component['statusForm'].getRawValue()).toEqual({
      name: 'To Do',
      color: '#64748b',
    });
  });

  it('should emit update when submitting an edited status', () => {
    const emitSpy = vi.spyOn(component.update, 'emit');

    (component as unknown as { startEdit: (status: StatusDefinition) => void }).startEdit(
      statuses[0],
    );
    component['statusForm'].setValue({
      name: 'In Review',
      color: '#3b82f6',
    });

    (component as unknown as { onSubmit: () => void }).onSubmit();

    expect(emitSpy).toHaveBeenCalledWith({
      id: 1,
      name: 'In Review',
      color: '#3b82f6',
    });
    expect((component as unknown as { editingId: () => number | null }).editingId()).toBeNull();
  });

  it('should emit create when submitting a new status', () => {
    const emitSpy = vi.spyOn(component.create, 'emit');

    component['statusForm'].setValue({
      name: 'Blocked',
      color: '#ef4444',
    });

    (component as unknown as { onSubmit: () => void }).onSubmit();

    expect(emitSpy).toHaveBeenCalledWith({
      name: 'Blocked',
      color: '#ef4444',
    });
  });
});
