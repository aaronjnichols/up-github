import { DragDropModule } from '@angular/cdk/drag-drop';
import { provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { beforeEach, describe, expect, it, vi } from 'vitest';

import { Task } from '../../viewmodels/task';
import { TaskBoard } from './task-board';

describe('TaskBoard', () => {
  let component: TaskBoard;
  let fixture: ComponentFixture<TaskBoard>;

  const mockStatuses = [
    { id: 1, name: 'To Do', color: '#64748b', sortOrder: 0, isSystem: false },
    { id: 2, name: 'In Progress', color: '#3b82f6', sortOrder: 1, isSystem: false },
    { id: 3, name: 'Completed', color: '#22c55e', sortOrder: 2, isSystem: true },
  ];

  const mockTasks: Task[] = [
    {
      id: 1,
      title: 'T1',
      status: 'To Do',
      priority: 'Low',
      assignees: [],
      tags: [],
      owner: { id: 'u1' },
    } as unknown as Task,
    {
      id: 2,
      title: 'T2',
      status: 'In Progress',
      priority: 'Medium',
      assignees: [],
      tags: [],
      owner: { id: 'u1' },
    } as unknown as Task,
  ];

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [TaskBoard, DragDropModule],
      providers: [provideZonelessChangeDetection()],
    }).compileComponents();

    fixture = TestBed.createComponent(TaskBoard);
    component = fixture.componentInstance;

    fixture.componentRef.setInput('tasks', mockTasks);
    fixture.componentRef.setInput('statusDefinitions', mockStatuses);

    fixture.detectChanges();
    await fixture.whenStable();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('should render columns based on status definitions', async () => {
    fixture.detectChanges();
    await fixture.whenStable();
    const columns = fixture.nativeElement.querySelectorAll('app-board-column');
    expect(columns.length).toBe(mockStatuses.length);
  });

  it('should group tasks by status', () => {
    const tasksByStatus = component['tasksByStatus']();
    expect(tasksByStatus['To Do'].length).toBe(1);
    expect(tasksByStatus['In Progress'].length).toBe(1);
    expect(tasksByStatus['Completed'].length).toBe(0);
  });

  it('should emit addTask when create button is clicked', () => {
    const emitSpy = vi.spyOn(component.addTask, 'emit');
    const buttons = fixture.nativeElement.querySelectorAll('button');
    const createButton = Array.from(buttons as NodeListOf<HTMLButtonElement>).find((b) =>
      b.textContent?.includes('Add Task'),
    );
    createButton?.click();
    expect(emitSpy).toHaveBeenCalled();
  });
});
