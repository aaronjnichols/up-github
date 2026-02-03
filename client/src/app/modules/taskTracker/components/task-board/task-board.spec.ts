import { DragDropModule } from '@angular/cdk/drag-drop';
import { provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { beforeEach, describe, expect, it, vi } from 'vitest';

import { Task } from '../../viewmodels/task';
import { TaskBoard } from './task-board';

describe('TaskBoard', () => {
  let component: TaskBoard;
  let fixture: ComponentFixture<TaskBoard>;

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
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('should render 3 columns', () => {
    const columns = fixture.nativeElement.querySelectorAll('app-board-column');
    expect(columns.length).toBe(3);
  });

  it('should group tasks by status', () => {
    const tasksByStatus = component['tasksByStatus']();
    expect(tasksByStatus['To Do'].length).toBe(1);
    expect(tasksByStatus['In Progress'].length).toBe(1);
    expect(tasksByStatus['Completed'].length).toBe(0);
  });

  it('should emit addTask when create button is clicked', () => {
    const emitSpy = vi.spyOn(component.addTask, 'emit');
    const button = fixture.nativeElement.querySelector('button');
    button.click();
    expect(emitSpy).toHaveBeenCalled();
  });
});
