import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { ProjectFolderService } from 'app/modules/projectFolderCreator/services/project-folder.service';
import { StandardService } from 'app/modules/projectFolderCreator/services/standard.service';
import { StandardDetailViewModel } from 'app/modules/projectFolderCreator/viewmodels/standard.view-model';
import { ProjectFolderCreatorIndex } from 'app/modules/projectFolderCreator/views/index';
import { CurrentUserService } from 'app/services/current-user/current-user-service';
import { of } from 'rxjs';

describe('ProjectFolderCreatorIndex', () => {
  let component: ProjectFolderCreatorIndex;
  let fixture: ComponentFixture<ProjectFolderCreatorIndex>;
  let standardService: jasmine.SpyObj<StandardService>;
  let projectFolderService: jasmine.SpyObj<ProjectFolderService>;

  const mockStandards: StandardDetailViewModel[] = [
    {
      id: 1,
      name: 'Standard 1',
      files: [],
      folders: [],
      servers: [
        {
          id: 1,
          name: 'Server 1',
          baseDirectory: '/base1',
          officeId: 1,
          office: { id: 1, name: 'Office 1' },
        },
      ],
    },
    {
      id: 2,
      name: 'Standard 2',
      files: [],
      folders: [],
      servers: [
        {
          id: 2,
          name: 'Server 2',
          baseDirectory: '/base2',
          officeId: 1,
          office: { id: 1, name: 'Office 1' },
        },
        {
          id: 3,
          name: 'Server 3',
          baseDirectory: '/base3',
          officeId: 2,
          office: { id: 2, name: 'Office 2' },
        },
      ],
    },
    {
      id: 3,
      name: 'Standard 3',
      files: [],
      folders: [],
      servers: [
        {
          id: 3,
          name: 'Server 3',
          baseDirectory: '/base3',
          officeId: 2,
          office: { id: 2, name: 'Office 2' },
        },
      ],
    },
  ];

  beforeEach(async () => {
    const standardServiceSpy = jasmine.createSpyObj('StandardService', ['getAll']);
    const projectFolderServiceSpy = jasmine.createSpyObj('ProjectFolderService', [
      'createProjectFolders',
      'getProjectFolders',
      'getProjectFolderLog',
    ]);
    projectFolderServiceSpy.getProjectFolders.and.returnValue(of([]));
    projectFolderServiceSpy.getProjectFolderLog.and.returnValue(of(''));

    const currentUserServiceSpy = jasmine.createSpyObj('CurrentUserService', ['getUser']);
    currentUserServiceSpy.getUser.and.returnValue(of({ claims: [] }));

    await TestBed.configureTestingModule({
      imports: [ProjectFolderCreatorIndex],
      providers: [
        { provide: StandardService, useValue: standardServiceSpy },
        { provide: ProjectFolderService, useValue: projectFolderServiceSpy },
        { provide: CurrentUserService, useValue: currentUserServiceSpy },
        provideRouter([]),
      ],
    }).compileComponents();

    standardService = TestBed.inject(StandardService) as jasmine.SpyObj<StandardService>;
    projectFolderService = TestBed.inject(
      ProjectFolderService,
    ) as jasmine.SpyObj<ProjectFolderService>;
    standardService.getAll.and.returnValue(of(mockStandards));

    fixture = TestBed.createComponent(ProjectFolderCreatorIndex);
    component = fixture.componentInstance;
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  describe('ngOnInit', () => {
    it('should load standards', () => {
      fixture.detectChanges();
      expect(standardService.getAll).toHaveBeenCalled();
    });

    it('should populate allStandards signal', () => {
      fixture.detectChanges();
      expect(component['allStandards']().length).toBe(3);
      expect(component['allStandards']()[0].name).toBe('Standard 1');
    });
  });

  describe('offices computed signal', () => {
    beforeEach(() => {
      fixture.detectChanges();
    });

    it('should derive offices from standards', () => {
      const offices = component['offices']();
      expect(offices.length).toBe(2);
      expect(offices.some((o) => o.name === 'Office 1')).toBe(true);
      expect(offices.some((o) => o.name === 'Office 2')).toBe(true);
    });

    it('should sort offices alphabetically', () => {
      const offices = component['offices']();
      expect(offices[0].name).toBe('Office 1');
      expect(offices[1].name).toBe('Office 2');
    });

    it('should return empty array when no standards loaded', () => {
      component['allStandards'].set([]);
      const offices = component['offices']();
      expect(offices.length).toBe(0);
    });

    it('should deduplicate offices from multiple standards', () => {
      const offices = component['offices']();
      const officeIds = offices.map((o) => o.id);
      expect(new Set(officeIds).size).toBe(officeIds.length);
    });
  });

  describe('onOfficeSelected', () => {
    beforeEach(() => {
      fixture.detectChanges();
    });

    it('should set selectedOfficeId when office is selected', () => {
      const office = { id: 1, name: 'Office 1' };
      component['onOfficeSelected'](office);
      expect(component['selectedOfficeId']()).toBe(1);
    });

    it('should reset selectedStandard when office is selected', () => {
      component['selectedStandard'].set(mockStandards[0]);
      component['onOfficeSelected']({ id: 1, name: 'Office 1' });
      expect(component['selectedStandard']()).toBeNull();
    });

    it('should handle null office selection', () => {
      component['selectedOfficeId'].set(1);
      component['onOfficeSelected'](null);
      expect(component['selectedOfficeId']()).toBeNull();
      expect(component['selectedStandard']()).toBeNull();
    });
  });

  describe('onStandardSelected', () => {
    it('should set selectedStandard when standard is selected', () => {
      const standard = mockStandards[0];
      component['onStandardSelected'](standard);
      expect(component['selectedStandard']()).toBe(standard);
    });

    it('should handle null standard selection', () => {
      component['onStandardSelected'](null);
      expect(component['selectedStandard']()).toBeNull();
    });
  });

  describe('availableStandards computed signal', () => {
    beforeEach(() => {
      fixture.detectChanges();
    });

    it('should return empty array when no office is selected', () => {
      component['selectedOfficeId'].set(null);
      expect(component['availableStandards']().length).toBe(0);
    });

    it('should return standards available for Office 1', () => {
      component['selectedOfficeId'].set(1);
      const availableStandards = component['availableStandards']();
      expect(availableStandards.length).toBe(2);
      expect(availableStandards.map((s) => s.name)).toContain('Standard 1');
      expect(availableStandards.map((s) => s.name)).toContain('Standard 2');
      expect(availableStandards.map((s) => s.name)).not.toContain('Standard 3');
    });

    it('should return standards available for Office 2', () => {
      component['selectedOfficeId'].set(2);
      const availableStandards = component['availableStandards']();
      expect(availableStandards.length).toBe(2);
      expect(availableStandards.map((s) => s.name)).toContain('Standard 2');
      expect(availableStandards.map((s) => s.name)).toContain('Standard 3');
      expect(availableStandards.map((s) => s.name)).not.toContain('Standard 1');
    });

    it('should sort standards alphabetically', () => {
      component['selectedOfficeId'].set(2);
      const availableStandards = component['availableStandards']();
      expect(availableStandards[0].name).toBe('Standard 2');
      expect(availableStandards[1].name).toBe('Standard 3');
    });

    it('should handle office with no standards', () => {
      component['selectedOfficeId'].set(999);
      expect(component['availableStandards']().length).toBe(0);
    });
  });

  describe('onSubmit', () => {
    beforeEach(() => {
      fixture.detectChanges();
    });

    it('should call service with correct payload when valid', () => {
      const office = { id: 1, name: 'Office 1' };
      component['onOfficeSelected'](office);
      const standard = mockStandards[1];
      component['onStandardSelected'](standard);
      component['form'].controls.projectNumber.enable();
      component['form'].controls.projectName.enable();
      component['form'].controls.projectNumber.setValue('12345678');
      component['form'].controls.projectName.setValue('My Project');
      projectFolderService.createProjectFolders.and.returnValue(of(void 0));

      component['onSubmit']();

      expect(projectFolderService.createProjectFolders).toHaveBeenCalledTimes(1);
      const arg = projectFolderService.createProjectFolders.calls.mostRecent().args[0];
      expect(arg.standardId).toBe(standard.id);
      expect(arg.serverId).toBe(standard.servers.find((s) => s.office.id === office.id)!.id);
      expect(arg.projectNumber).toBe('12345678');
      expect(arg.projectName).toBe('My Project');
    });

    it('should set errorMessage when no matching server', () => {
      const office = { id: 999, name: 'Unknown' };
      component['onOfficeSelected'](office);
      const standard = mockStandards[0];
      component['onStandardSelected'](standard);
      component['form'].controls.projectNumber.enable();
      component['form'].controls.projectNumber.setValue('99999999');
      component['onSubmit']();
      expect(component['errorMessage']()).toBe('No server found for selected office/standard');
      expect(projectFolderService.createProjectFolders).not.toHaveBeenCalled();
    });
  });
});
