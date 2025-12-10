import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { ProjectFolderCreatorNavBar } from 'app/modules/projectFolderCreator/components/project-folder-creator-nav-bar/project-folder-creator-nav-bar';

describe('ProjectFolderCreatorNavBar', () => {
  let component: ProjectFolderCreatorNavBar;
  let fixture: ComponentFixture<ProjectFolderCreatorNavBar>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [ProjectFolderCreatorNavBar],
      providers: [provideRouter([])],
    }).compileComponents();

    fixture = TestBed.createComponent(ProjectFolderCreatorNavBar);
    component = fixture.componentInstance;
    fixture.componentRef.setInput('isAdmin', true);
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('should render nav bar with page title', () => {
    const compiled = fixture.nativeElement as HTMLElement;
    expect(compiled.querySelector('app-nav-bar')).toBeTruthy();
  });

  it('should have home link', () => {
    const compiled = fixture.nativeElement as HTMLElement;
    const links = compiled.querySelectorAll('app-nav-bar-item-internal-link');
    expect(links.length).toBe(2);
  });

  it('should have admin link', () => {
    const compiled = fixture.nativeElement as HTMLElement;
    const links = compiled.querySelectorAll('app-nav-bar-item-internal-link');
    const linkTexts = Array.from(links).map((link) => link.textContent?.trim());
    expect(linkTexts).toContain('Home');
    expect(linkTexts).toContain('Admin');
  });
});
