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

  it('should prefer a single row in compact mode', () => {
    fixture.componentRef.setInput('compact', true);
    fixture.detectChanges();

    const rootRow = fixture.nativeElement.querySelector('div.flex.items-center.gap-3');
    const searchRow = fixture.nativeElement.querySelector('div.flex.min-w-0.items-center.gap-2');
    const controlRow = fixture.nativeElement.querySelector(
      'div.flex.items-center.justify-end.gap-2',
    );

    expect(rootRow.className).toContain('flex-nowrap');
    expect(searchRow.className).toContain('flex-nowrap');
    expect(controlRow.className).toContain('flex-nowrap');
  });
});
