import { provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { FormControl, FormGroup } from '@angular/forms';
import { TaskPropertyGrid } from './task-property-grid';

describe('TaskPropertyGrid', () => {
  let component: TaskPropertyGrid;
  let fixture: ComponentFixture<TaskPropertyGrid>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [TaskPropertyGrid],
      providers: [provideZonelessChangeDetection()],
    }).compileComponents();

    fixture = TestBed.createComponent(TaskPropertyGrid);
    component = fixture.componentInstance;
    fixture.componentRef.setInput(
      'form',
      new FormGroup({
        dueDate: new FormControl(''),
        priority: new FormControl('Medium'),
      }),
    );
    fixture.componentRef.setInput('selectedAssignees', []);
    fixture.componentRef.setInput('projectMembers', []);
    fixture.componentRef.setInput('selectedTags', []);
    fixture.componentRef.setInput('availableTags', []);
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('should not render assignees section for personal tasks', () => {
    fixture.componentRef.setInput('isProjectBound', false);
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).not.toContain('Assignees');
  });

  it('should render assignees section for project tasks', () => {
    fixture.componentRef.setInput('isProjectBound', true);
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('Assignees');
  });

  it('should not render assignees section when hidden for project tasks', () => {
    fixture.componentRef.setInput('isProjectBound', true);
    fixture.componentRef.setInput('showAssignees', false);
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).not.toContain('Assignees');
  });
});
