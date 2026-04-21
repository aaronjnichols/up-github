import { ComponentFixture, TestBed } from '@angular/core/testing';
import { vi } from 'vitest';
import { Task } from '../../viewmodels/task';
import { TaskItem } from './task-item';

describe('TaskItem', () => {
  let component: TaskItem;
  let fixture: ComponentFixture<TaskItem>;

  const mockTask: Task = {
    id: 1,
    title: 'Test Task',
    status: 'To Do',
    priority: 'High',
    dueDate: new Date().toISOString(),
    assignees: [],
    tags: [],
    projectId: 1,
    projectName: 'Test Project',
    createdUtc: Date.now(),
    owner: {
      id: 'user-1',
      email: 'test@example.com',
      displayName: 'Test User',
    },
    createdBy: 'Test User',
  } as Task;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [TaskItem],
    }).compileComponents();

    fixture = TestBed.createComponent(TaskItem);
    component = fixture.componentInstance;
    fixture.componentRef.setInput('task', mockTask);
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('should display task title', () => {
    const element: HTMLElement = fixture.nativeElement;
    expect(element.textContent).toContain('Test Task');
  });

  it('should emit toggleComplete when checkbox clicked', () => {
    const spy = vi.spyOn(component.toggleComplete, 'emit');
    const button = fixture.nativeElement.querySelector('button');
    button.click();
    expect(spy).toHaveBeenCalledWith(mockTask);
  });

  it('should emit edit when task details clicked', () => {
    const spy = vi.spyOn(component.edit, 'emit');
    const details = fixture.nativeElement.querySelector('.flex-1.items-center');
    details.click();
    expect(spy).toHaveBeenCalledWith(mockTask);
  });

  it('should apply line-through class when task is completed', () => {
    fixture.componentRef.setInput('task', { ...mockTask, status: 'Completed' });
    fixture.detectChanges();
    const titleElement = fixture.nativeElement.querySelector('.truncate');
    expect(titleElement.classList.contains('line-through')).toBe(true);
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
