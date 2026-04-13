import { provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { beforeEach, describe, expect, it, vi } from 'vitest';

import { Task } from '../../viewmodels/task';
import { TaskCard } from './task-card';

describe('TaskCard', () => {
  let component: TaskCard;
  let fixture: ComponentFixture<TaskCard>;

  const mockTask: Task = {
    id: 1,
    title: 'Test Task',
    description: 'Test Description',
    status: 'To Do',
    priority: 'High',
    dueDate: new Date().toISOString(),
    assignees: [
      { id: 1, user: { id: 'u1', email: 'u1@ex.com', displayName: 'User 1' }, createdUtc: 0 },
    ],
    tags: [{ id: 1, name: 'Tag 1', color: '#ff0000', createdUtc: 0, createdBy: 'Admin' }],
    owner: { id: 'o1', email: 'o1@ex.com', displayName: 'Owner' },
    createdUtc: 0,
    createdBy: 'Admin',
  } as Task;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [TaskCard],
      providers: [provideZonelessChangeDetection()],
    }).compileComponents();

    fixture = TestBed.createComponent(TaskCard);
    component = fixture.componentInstance;
    fixture.componentRef.setInput('task', mockTask);
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('should render task title', () => {
    const compiled = fixture.nativeElement as HTMLElement;
    expect(compiled.querySelector('h4')?.textContent).toContain('Test Task');
  });

  it('should emit clicked event when card is clicked', () => {
    const emitSpy = vi.spyOn(component.clicked, 'emit');
    const card = fixture.nativeElement.querySelector('.task-card');
    card.click();
    expect(emitSpy).toHaveBeenCalledWith(mockTask);
  });

  it('should show priority when in visibleFields', () => {
    fixture.componentRef.setInput('visibleFields', ['priority']);
    fixture.detectChanges();
    expect(fixture.nativeElement.querySelector('app-task-priority-renderer')).toBeTruthy();
  });

  it('should hide priority when not in visibleFields', () => {
    fixture.componentRef.setInput('visibleFields', ['title']);
    fixture.detectChanges();
    expect(fixture.nativeElement.querySelector('app-task-priority-renderer')).toBeFalsy();
  });

  it('should color overdue due dates with the Atwell red token', () => {
    fixture.componentRef.setInput('task', { ...mockTask, dueDate: '2000-01-01T12:00:00Z' });
    fixture.detectChanges();

    const dueDateElement = fixture.nativeElement.querySelector(
      '[style*="--color-atwell-red"]',
    ) as HTMLElement | null;

    expect(dueDateElement).not.toBeNull();
    expect(dueDateElement?.style.color).toBe('var(--color-atwell-red)');
  });
});
