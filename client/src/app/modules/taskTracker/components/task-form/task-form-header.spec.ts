import { provideZonelessChangeDetection, signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { vi } from 'vitest';
import { TaskTrackerStore } from '../../services/store';
import { TaskFormHeader } from './task-form-header';

describe('TaskFormHeader', () => {
  let component: TaskFormHeader;
  let fixture: ComponentFixture<TaskFormHeader>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [TaskFormHeader],
      providers: [
        provideZonelessChangeDetection(),
        {
          provide: TaskTrackerStore,
          useValue: {
            projects: signal([]),
          },
        },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(TaskFormHeader);
    component = fixture.componentInstance;
    fixture.componentRef.setInput('status', 'To Do');
    fixture.componentRef.setInput('projectName', 'A New Project');
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('should render the parent task breadcrumb when enabled', () => {
    fixture.componentRef.setInput('showParentTaskBreadcrumb', true);
    fixture.componentRef.setInput('parentTaskTitle', 'Parent Task');
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('A New Project');
    expect(fixture.nativeElement.textContent).toContain('Parent Task');
  });

  it('should not render the parent task breadcrumb when disabled', () => {
    fixture.componentRef.setInput('showParentTaskBreadcrumb', false);
    fixture.componentRef.setInput('parentTaskTitle', 'Parent Task');
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).not.toContain('Parent Task');
  });

  it('should emit parentTaskClicked when parent breadcrumb is clicked', () => {
    const emitSpy = vi.spyOn(component.parentTaskClicked, 'emit');
    fixture.componentRef.setInput('showParentTaskBreadcrumb', true);
    fixture.componentRef.setInput('parentTaskTitle', 'Parent Task');
    fixture.componentRef.setInput('currentParentTaskId', 42);
    fixture.detectChanges();

    const parentButton = fixture.nativeElement.querySelector(
      'button[title="Open parent task: Parent Task"]',
    ) as HTMLButtonElement;
    parentButton.click();
    fixture.detectChanges();

    expect(emitSpy).toHaveBeenCalledWith(42);
  });

  it('should emit closeRequested when the close button is clicked', () => {
    const emitSpy = vi.spyOn(component.closeRequested, 'emit');
    fixture.componentRef.setInput('showCloseButton', true);
    fixture.detectChanges();

    const closeButton = fixture.nativeElement.querySelector(
      'button[title="Close Panel"]',
    ) as HTMLButtonElement;
    closeButton.click();
    fixture.detectChanges();

    expect(emitSpy).toHaveBeenCalled();
  });
});
