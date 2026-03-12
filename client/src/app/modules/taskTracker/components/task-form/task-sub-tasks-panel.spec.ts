import { provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { By } from '@angular/platform-browser';
import { SubTaskSummary } from '../../viewmodels/task';
import { TaskSubTasksPanel } from './task-sub-tasks-panel';

describe('TaskSubTasksPanel', () => {
  let component: TaskSubTasksPanel;
  let fixture: ComponentFixture<TaskSubTasksPanel>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [TaskSubTasksPanel],
      providers: [provideZonelessChangeDetection()],
    }).compileComponents();

    fixture = TestBed.createComponent(TaskSubTasksPanel);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('should show empty state when no sub-tasks exist', () => {
    fixture.componentRef.setInput('subTasks', []);
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('Break this task into smaller steps');
  });

  it('should render sub-task titles and count badge', () => {
    const subTasks: SubTaskSummary[] = [
      {
        id: 1,
        title: 'First sub-task',
        status: 'To Do',
        priority: 'Medium',
        assignees: [],
      },
      {
        id: 2,
        title: 'Second sub-task',
        status: 'Completed',
        priority: 'Low',
        assignees: [],
        completedAt: '2026-01-01T00:00:00Z',
      },
    ];
    fixture.componentRef.setInput('subTasks', subTasks);
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('First sub-task');
    expect(fixture.nativeElement.textContent).toContain('Second sub-task');
    expect(fixture.nativeElement.textContent).toContain('2');
  });

  it('should emit addSubTaskClicked when add button is clicked', () => {
    const emitSpy = vi.spyOn(component.addSubTaskClicked, 'emit');
    fixture.componentRef.setInput('subTasks', []);
    fixture.detectChanges();
    const addButton: HTMLButtonElement = fixture.nativeElement.querySelector(
      'button.btn.btn-outline.btn-sm',
    );

    addButton.click();

    expect(emitSpy).toHaveBeenCalledOnce();
  });

  it('should hide add button when creating sub-tasks is disabled', () => {
    fixture.componentRef.setInput('subTasks', [
      {
        id: 12,
        title: 'Existing sub-task',
        status: 'To Do',
        priority: 'Medium',
        assignees: [],
      },
    ]);
    fixture.componentRef.setInput('canAddSubTasks', false);
    fixture.detectChanges();

    const addButton = fixture.nativeElement.querySelector('button.btn.btn-outline.btn-sm');

    expect(addButton).toBeNull();
    expect(fixture.nativeElement.textContent).toContain('Existing sub-task');
  });

  it('should emit subTaskClicked with selected id', () => {
    const emitSpy = vi.spyOn(component.subTaskClicked, 'emit');
    fixture.componentRef.setInput('subTasks', [
      {
        id: 99,
        title: 'Clickable sub-task',
        status: 'To Do',
        priority: 'High',
        assignees: [],
      },
    ]);
    fixture.detectChanges();
    const row = fixture.debugElement.query(By.css('[role="button"]'));

    row.nativeElement.click();

    expect(emitSpy).toHaveBeenCalledWith(99);
  });

  it('should toggle panel content when header is clicked', () => {
    fixture.componentRef.setInput('subTasks', [
      {
        id: 77,
        title: 'Toggle me',
        status: 'To Do',
        priority: 'Medium',
        assignees: [],
      },
    ]);
    fixture.detectChanges();
    const headerButton: HTMLButtonElement = fixture.nativeElement.querySelector(
      'button.flex.flex-1.items-center.justify-between.rounded-md',
    );

    expect(fixture.nativeElement.textContent).toContain('Toggle me');

    headerButton.click();
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).not.toContain('Toggle me');
  });
});
