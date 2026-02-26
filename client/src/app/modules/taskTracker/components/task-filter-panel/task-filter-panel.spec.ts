import { provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { vi } from 'vitest';
import { TeamMember } from '../../viewmodels/task';
import { TaskFilterPanel } from './task-filter-panel';

describe('TaskFilterPanel', () => {
  let component: TaskFilterPanel;
  let fixture: ComponentFixture<TaskFilterPanel>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [TaskFilterPanel],
      providers: [provideZonelessChangeDetection()],
    }).compileComponents();

    fixture = TestBed.createComponent(TaskFilterPanel);
    component = fixture.componentInstance;
    fixture.componentRef.setInput('taskFilter', '');
    fixture.componentRef.setInput('hideCompleted', true);
    fixture.componentRef.setInput('assigneeOptions', []);
    fixture.componentRef.setInput('selectedAssigneeEmails', new Set<string>());
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('should emit assignee toggled', () => {
    const emit = vi.fn();
    component.assigneeToggled.subscribe(emit);
    fixture.componentRef.setInput('assigneeOptions', [
      {
        id: '1000',
        name: 'Taylor Nguyen',
        email: 'taylor@example.com',
        role: 'Team Member',
      } satisfies TeamMember,
    ]);
    fixture.detectChanges();

    const button = fixture.nativeElement.querySelector('button[title="Taylor Nguyen"]');
    button.click();

    expect(emit).toHaveBeenCalledWith('taylor@example.com');
  });
});
