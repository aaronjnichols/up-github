import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ProjectManagerSelectorComponent } from './project-manager-selector';

describe('ProjectManagerSelectorComponent', () => {
  let component: ProjectManagerSelectorComponent;
  let fixture: ComponentFixture<ProjectManagerSelectorComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [ProjectManagerSelectorComponent],
    }).compileComponents();

    fixture = TestBed.createComponent(ProjectManagerSelectorComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
