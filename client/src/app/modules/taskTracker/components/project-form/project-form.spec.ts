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
});
