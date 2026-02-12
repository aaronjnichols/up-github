import { provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { vi } from 'vitest';
import { Task } from '../../viewmodels/task';
import { TaskListColumnViewModel } from '../../viewmodels/task-list-column';
import { TaskList } from './task-list';

describe('TaskList', () => {
  let component: TaskList;
  let fixture: ComponentFixture<TaskList>;

  const mockTasks: Task[] = [
    {
      id: 1,
      title: 'Task 1',
      status: 'To Do',
      priority: 'High',
      dueDate: new Date().toISOString(),
      assignees: [],
      tags: [],
      owner: {
        id: 'user-1',
        email: 'test@example.com',
        displayName: 'Test User',
      },
      createdUtc: Date.now(),
      createdBy: 'Test User',
      customFieldValues: [],
    } as Task,
  ];

  const columns: TaskListColumnViewModel[] = [
    {
      columnKey: 'system:Title',
      label: 'Title',
      columnType: 'System',
      isVisible: true,
      sortOrder: 0,
    },
  ];

  beforeEach(async () => {
    if (typeof HTMLElement.prototype.scrollTo !== 'function') {
      HTMLElement.prototype.scrollTo = vi.fn();
    }

    await TestBed.configureTestingModule({
      imports: [TaskList],
      providers: [provideZonelessChangeDetection()],
    }).compileComponents();

    fixture = TestBed.createComponent(TaskList);
    component = fixture.componentInstance;

    fixture.componentRef.setInput('tasks', mockTasks);
    fixture.componentRef.setInput('visibleColumns', columns);
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('should format cell correctly', () => {
    const date = new Date('2026-01-16T12:00:00Z');
    const testTask: Task = { ...mockTasks[0], dueDate: date.toISOString() };
    const formatted = component['formatCell'](testTask, 'system:DueDate');
    expect(formatted).toBe(date.toLocaleDateString());
  });

  it('should compute column definitions', () => {
    const defs = component['columnDefs']();
    expect(defs.length).toBeGreaterThan(0);
  });
});
