import { provideZonelessChangeDetection, signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { TaskTrackerStore } from '../../services/store';
import { ProjectForm } from './project-form';

describe('ProjectForm', () => {
  let component: ProjectForm;
  let fixture: ComponentFixture<ProjectForm>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [ProjectForm],
      providers: [
        provideZonelessChangeDetection(),
        {
          provide: TaskTrackerStore,
          useValue: {
            templates: signal([]),
          },
        },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(ProjectForm);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should disable submit until the required name is populated', () => {
    expect(component.submitDisabled()).toBe(true);

    component['projectForm'].controls.name.setValue('New Project');
    fixture.detectChanges();

    expect(component.submitDisabled()).toBe(false);
  });

  it('should preserve unsaved edits when the same project refreshes', () => {
    fixture.componentRef.setInput('project', {
      id: 101,
      name: 'Existing Project',
      description: 'Original description',
      subTasksEnabled: true,
      subTaskAssigneesEnabled: true,
    });
    fixture.detectChanges();

    component['projectForm'].patchValue({
      name: 'Existing Project Updated',
      description: 'Updated description',
    });
    component['projectForm'].markAsDirty();
    fixture.detectChanges();

    fixture.componentRef.setInput('project', {
      id: 101,
      name: 'Existing Project',
      description: 'Original description',
      subTasksEnabled: true,
      subTaskAssigneesEnabled: true,
    });
    fixture.detectChanges();

    expect(component['projectForm'].getRawValue()).toMatchObject({
      name: 'Existing Project Updated',
      description: 'Updated description',
    });
    expect(component.submitDisabled()).toBe(false);
  });
});
