import { DragDropModule } from '@angular/cdk/drag-drop';
import { provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { beforeEach, describe, expect, it } from 'vitest';

import { Task } from '../../viewmodels/task';
import { BoardColumn } from './board-column';

describe('BoardColumn', () => {
  let component: BoardColumn;
  let fixture: ComponentFixture<BoardColumn>;

  const mockTasks: Task[] = [
    {
      id: 1,
      title: 'Task 1',
      status: 'To Do',
      priority: 'High',
      assignees: [],
      tags: [],
      owner: { id: 'u1', email: 'u1@ex.com', displayName: 'User 1' },
      createdUtc: 0,
      createdBy: 'Admin',
    } as Task,
  ];

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [BoardColumn, DragDropModule],
      providers: [provideZonelessChangeDetection()],
    }).compileComponents();

    fixture = TestBed.createComponent(BoardColumn);
    component = fixture.componentInstance;
    fixture.componentRef.setInput('status', 'To Do');
    fixture.componentRef.setInput('tasks', mockTasks);
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('should render status name', () => {
    const compiled = fixture.nativeElement as HTMLElement;
    expect(compiled.querySelector('h3')?.textContent).toContain('To Do');
  });

  it('should show task count badge', () => {
    const compiled = fixture.nativeElement as HTMLElement;
    expect(compiled.querySelector('.badge')?.textContent).toContain('1');
  });

  it('should render task cards', () => {
    const cards = fixture.nativeElement.querySelectorAll('app-task-card');
    expect(cards.length).toBe(1);
  });

  it('should show empty state when no tasks', () => {
    fixture.componentRef.setInput('tasks', []);
    fixture.detectChanges();
    expect(fixture.nativeElement.querySelector('app-icon[iconCode="inbox"]')).toBeTruthy();
  });
});
