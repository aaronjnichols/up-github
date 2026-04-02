import { NO_ERRORS_SCHEMA } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { ProjectFolderService } from 'app/modules/projectFolderCreator/services/project-folder.service';
import { StandardService } from 'app/modules/projectFolderCreator/services/standard.service';
import { StandardDetailViewModel } from 'app/modules/projectFolderCreator/viewmodels/standard.view-model';
import { ProjectFolderCreatorIndex } from 'app/modules/projectFolderCreator/views/index';
import { CurrentUserService } from 'app/services/current-user/current-user-service';
import { TelemetryContextService } from 'app/services/telemetry/telemetry-context-service';
import { of, throwError } from 'rxjs';
import type { MockedObject } from 'vitest';

describe('ProjectFolderCreatorIndex', () => {
  let component: ProjectFolderCreatorIndex;
  let fixture: ComponentFixture<ProjectFolderCreatorIndex>;
  let standardService: MockedObject<StandardService>;
  let projectFolderService: MockedObject<ProjectFolderService>;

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
          isParentFolderRequired: false,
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
          isParentFolderRequired: false,
          office: { id: 1, name: 'Office 1' },
        },
        {
          id: 3,
          name: 'Server 3',
          baseDirectory: '/base3',
          officeId: 2,
          isParentFolderRequired: false,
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
          isParentFolderRequired: false,
          office: { id: 2, name: 'Office 2' },
        },
      ],
    },
  ];

  beforeEach(async () => {
    const standardServiceSpy = {
      getAll: vi.fn(),
    };
    const projectFolderServiceSpy = {
      createProjectFolders: vi.fn(),
      getProjectFolders: vi.fn(),
      getProjectFolderLog: vi.fn(),
    };
    projectFolderServiceSpy.getProjectFolders.mockReturnValue(of([]));
    projectFolderServiceSpy.getProjectFolderLog.mockReturnValue(of(''));

    const currentUserServiceSpy = {
      getUser: vi.fn(),
    };
    const telemetryContextServiceSpy = {
      recordAction: vi.fn(),
      setOperationContext: vi.fn(),
    };
    currentUserServiceSpy.getUser.mockReturnValue(of({ claims: [] }));

    await TestBed.configureTestingModule({
      imports: [ProjectFolderCreatorIndex],
      providers: [
        { provide: StandardService, useValue: standardServiceSpy },
        { provide: ProjectFolderService, useValue: projectFolderServiceSpy },
        { provide: CurrentUserService, useValue: currentUserServiceSpy },
        { provide: TelemetryContextService, useValue: telemetryContextServiceSpy },
        provideRouter([]),
      ],
    })
      .overrideComponent(ProjectFolderCreatorIndex, {
        set: {
          imports: [],
          schemas: [NO_ERRORS_SCHEMA],
        },
      })
      .compileComponents();

    standardService = TestBed.inject(StandardService) as MockedObject<StandardService>;
    projectFolderService = TestBed.inject(
      ProjectFolderService,
    ) as MockedObject<ProjectFolderService>;
    standardService.getAll.mockReturnValue(of(mockStandards));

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

    it('should show standard column instead of modified by column', () => {
      fixture.detectChanges();
      const headerNames = component['columnDefs']().map((column) => column.headerName);
      expect(headerNames).toContain('Standard');
      expect(headerNames).not.toContain('Modified By');
    });

    it('should resolve standard name from standardId in standard column', () => {
      fixture.detectChanges();
      const standardsColumn = component['columnDefs']().find(
        (column) => column.headerName === 'Standard',
      );
      const valueGetter = standardsColumn?.valueGetter;
      expect(typeof valueGetter).toBe('function');
      if (typeof valueGetter !== 'function') {
        return;
      }
      const value = valueGetter({ data: { standardId: 2 } } as never);
      expect(value).toBe('Standard 2');
    });
  });

  describe('onSuccess', () => {
    it('should reset modal signals and reload project folders', () => {
      component['showCreateModal'].set(true);
      component['showSuccessModal'].set(false);
      const reloadSpy = vi.spyOn(projectFolderService, 'getProjectFolders');

      component['onSuccess']();

      expect(component['showCreateModal']()).toBe(false);
      expect(component['showSuccessModal']()).toBe(true);
      expect(reloadSpy).toHaveBeenCalled();
    });
  });

  describe('onViewLog', () => {
    it('should set log signals and call service', () => {
      const log = 'Test log content';
      projectFolderService.getProjectFolderLog.mockReturnValue(of(log));

      component['onViewLog'](123);

      expect(component['showLogModal']()).toBe(true);
      expect(component['logLoading']()).toBe(false);
      expect(component['folderLog']()).toBe(log);
      expect(projectFolderService.getProjectFolderLog).toHaveBeenCalledWith(123);
    });

    it('should handle error when loading log', () => {
      const errorResponse = { status: 500, error: { message: 'Server error' } };
      projectFolderService.getProjectFolderLog.mockReturnValue(throwError(() => errorResponse));

      component['onViewLog'](123);

      expect(component['logLoading']()).toBe(false);
      expect(component['logError']()).toBe('Server error');
    });
  });

  describe('showTour', () => {
    it('should set isShowingTour signal to true', () => {
      expect(component['isShowingTour']()).toBe(false);
      component['showTour']();
      expect(component['isShowingTour']()).toBe(true);
    });
  });
});
