import { ComponentFixture, TestBed } from '@angular/core/testing';
import { OfficeService } from 'app/modules/projectFolderCreator/services/office.service';
import { ServerService } from 'app/modules/projectFolderCreator/services/server.service';
import { StandardService } from 'app/modules/projectFolderCreator/services/standard.service';
import {
  OfficeDetailViewModel,
  OfficeViewModel,
} from 'app/modules/projectFolderCreator/viewmodels/office.view-model';
import {
  ServerDetailViewModel,
  ServerViewModel,
} from 'app/modules/projectFolderCreator/viewmodels/server.view-model';
import { StandardDetailViewModel } from 'app/modules/projectFolderCreator/viewmodels/standard.view-model';
import { ProjectFolderCreatorAdmin } from 'app/modules/projectFolderCreator/views/admin';
import { of } from 'rxjs';
import type { MockedObject } from 'vitest';

describe('ProjectFolderCreatorAdmin', () => {
  let component: ProjectFolderCreatorAdmin;
  let fixture: ComponentFixture<ProjectFolderCreatorAdmin>;
  let standardService: MockedObject<StandardService>;
  let serverService: MockedObject<ServerService>;
  let officeService: MockedObject<OfficeService>;

  const mockStandards: StandardDetailViewModel[] = [
    {
      id: 1,
      name: 'Standard 1',
      folders: [],
      files: [],
      servers: [],
    },
    {
      id: 2,
      name: 'Standard 2',
      folders: [],
      files: [],
      servers: [],
    },
  ];

  const mockServers: ServerViewModel[] = [
    {
      id: 1,
      name: 'Server 1',
      alias: 'S1',
      baseDirectory: '/base1',
      officeId: 1,
      isParentFolderRequired: false,
      office: { id: 1, name: 'Office 1' },
    },
    {
      id: 2,
      name: 'Server 2',
      alias: 'S2',
      baseDirectory: '/base2',
      officeId: 1,
      isParentFolderRequired: false,
      office: { id: 1, name: 'Office 1' },
    },
  ];

  beforeEach(async () => {
    const standardServiceSpy = {
      getAll: vi.fn(),
    };
    const serverServiceSpy = {
      getAll: vi.fn(),
      getById: vi.fn(),
      delete: vi.fn(),
      removeStandard: vi.fn(),
    };
    const officeServiceSpy = {
      getAll: vi.fn(),
      getById: vi.fn(),
      delete: vi.fn(),
    };

    await TestBed.configureTestingModule({
      imports: [ProjectFolderCreatorAdmin],
      providers: [
        { provide: StandardService, useValue: standardServiceSpy },
        { provide: ServerService, useValue: serverServiceSpy },
        { provide: OfficeService, useValue: officeServiceSpy },
      ],
    }).compileComponents();

    standardService = TestBed.inject(StandardService) as MockedObject<StandardService>;
    serverService = TestBed.inject(ServerService) as MockedObject<ServerService>;
    officeService = TestBed.inject(OfficeService) as MockedObject<OfficeService>;

    standardService.getAll.mockReturnValue(of(mockStandards));
    serverService.getAll.mockReturnValue(of(mockServers));
    officeService.getAll.mockReturnValue(of([]));

    fixture = TestBed.createComponent(ProjectFolderCreatorAdmin);
    component = fixture.componentInstance;
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  describe('onStandardUpdated', () => {
    it('should update selectedStandard with new standard data', () => {
      const originalStandard = mockStandards[0];
      component['selectedStandard'].set(originalStandard);

      const updatedStandard: StandardDetailViewModel = {
        ...originalStandard,
        name: 'Updated Standard Name',
      };

      component['onStandardUpdated'](updatedStandard);

      expect(component['selectedStandard']()).toEqual(updatedStandard);
    });

    it('should update the standards list with the updated standard', () => {
      component['standards'].set([...mockStandards]);
      const originalStandard = mockStandards[0];

      const updatedStandard: StandardDetailViewModel = {
        ...originalStandard,
        name: 'Updated Standard Name',
      };

      component['onStandardUpdated'](updatedStandard);

      const standards = component['standards']();
      expect(standards[0]).toEqual(updatedStandard);
      expect(standards[0].name).toBe('Updated Standard Name');
      expect(standards[1]).toEqual(mockStandards[1]);
    });

    it('should not reload all standards when updating standard name', () => {
      component['standards'].set([...mockStandards]);
      standardService.getAll.mockClear();

      const updatedStandard: StandardDetailViewModel = {
        ...mockStandards[0],
        name: 'New Name',
      };

      component['onStandardUpdated'](updatedStandard);

      expect(standardService.getAll).not.toHaveBeenCalled();
    });

    it('should handle updating a standard not in the list gracefully', () => {
      component['standards'].set([...mockStandards]);

      const newStandard: StandardDetailViewModel = {
        id: 999,
        name: 'Non-existent Standard',
        folders: [],
        files: [],
        servers: [],
      };

      component['onStandardUpdated'](newStandard);

      const standards = component['standards']();
      expect(standards.length).toBe(2);
      expect(standards).toEqual(mockStandards);
    });
  });

  describe('onServersUpdated', () => {
    it('should update selectedStandard servers without reloading standards', () => {
      const standard = mockStandards[0];
      component['selectedStandard'].set(standard);
      component['standards'].set([...mockStandards]);
      standardService.getAll.mockClear();

      const updatedServers: ServerViewModel[] = [mockServers[0]];

      component['onServersUpdated'](updatedServers);

      expect(component['selectedStandard']()?.servers).toEqual(updatedServers);
      expect(standardService.getAll).not.toHaveBeenCalled();
    });

    it('should not update if selectedStandard is null', () => {
      component['selectedStandard'].set(null);
      const updatedServers: ServerViewModel[] = [mockServers[0]];

      expect(() => component['onServersUpdated'](updatedServers)).not.toThrow();
      expect(component['selectedStandard']()).toBeNull();
    });

    it('should preserve other standard properties when updating servers', () => {
      const standard: StandardDetailViewModel = {
        id: 1,
        name: 'Test Standard',
        folders: [{ id: 1, name: 'Folder 1', parentFolderId: null, standardId: 1 }],
        files: [{ id: 1, name: 'File 1', folderId: 1, standardId: 1 }],
        servers: [],
      };
      component['selectedStandard'].set(standard);

      const updatedServers: ServerViewModel[] = [mockServers[0], mockServers[1]];

      component['onServersUpdated'](updatedServers);

      const result = component['selectedStandard']();
      expect(result?.id).toBe(1);
      expect(result?.name).toBe('Test Standard');
      expect(result?.folders).toEqual(standard.folders);
      expect(result?.files).toEqual(standard.files);
      expect(result?.servers).toEqual(updatedServers);
    });
  });

  describe('Server Delete', () => {
    const mockServerDetail: ServerDetailViewModel = {
      id: 1,
      name: 'Server 1',
      alias: 'S1',
      baseDirectory: '/base1',
      officeId: 1,
      isParentFolderRequired: false,
      officeName: 'Office 1',
      standards: [],
    };

    const mockServerDetailWithStandards: ServerDetailViewModel = {
      id: 1,
      name: 'Server 1',
      alias: 'S1',
      baseDirectory: '/base1',
      officeId: 1,
      isParentFolderRequired: false,
      officeName: 'Office 1',
      standards: [
        { id: 1, name: 'Standard 1' },
        { id: 2, name: 'Standard 2' },
      ],
    };

    it('should open delete modal and fetch server details when openDeleteServerModal is called', () => {
      const server = mockServers[0];
      serverService.getById.mockReturnValue(of(mockServerDetail));

      component['openDeleteServerModal'](server);

      expect(component['isDeleteServerModalVisible']()).toBe(true);
      expect(component['serverToDelete']()).toEqual(server);
      expect(serverService.getById).toHaveBeenCalledWith(server.id);
    });

    it('should close delete modal and clear all server delete state when closeDeleteServerModal is called', () => {
      const server = mockServers[0];
      component['serverToDelete'].set(server);
      component['serverDetailToDelete'].set(mockServerDetail);
      component['isDeleteServerModalVisible'].set(true);

      component['closeDeleteServerModal']();

      expect(component['isDeleteServerModalVisible']()).toBe(false);
      expect(component['serverToDelete']()).toBeNull();
      expect(component['serverDetailToDelete']()).toBeNull();
    });

    it('should delete server without removing standards when server has no standards', () => {
      component['serverDetailToDelete'].set(mockServerDetail);
      serverService.delete.mockReturnValue(of(void 0));
      serverService.getAll.mockReturnValue(of([mockServers[1]]));

      component['confirmDeleteServer']();

      expect(serverService.removeStandard).not.toHaveBeenCalled();
      expect(serverService.delete).toHaveBeenCalledWith(mockServerDetail.id);
    });

    it('should remove standard associations before deleting server when server has standards', () => {
      component['serverDetailToDelete'].set(mockServerDetailWithStandards);
      serverService.removeStandard.mockReturnValue(of(void 0));
      serverService.delete.mockReturnValue(of(void 0));
      serverService.getAll.mockReturnValue(of([mockServers[1]]));

      component['confirmDeleteServer']();

      expect(serverService.removeStandard).toHaveBeenCalledTimes(2);
      expect(serverService.removeStandard).toHaveBeenCalledWith(1, 1);
      expect(serverService.removeStandard).toHaveBeenCalledWith(1, 2);
      expect(serverService.delete).toHaveBeenCalledWith(1);
    });

    it('should not delete if serverDetailToDelete is null', () => {
      component['serverDetailToDelete'].set(null);

      component['confirmDeleteServer']();

      expect(serverService.delete).not.toHaveBeenCalled();
    });

    it('should set loading states correctly during delete process', () => {
      component['serverDetailToDelete'].set(mockServerDetail);
      serverService.delete.mockReturnValue(of(void 0));
      serverService.getAll.mockReturnValue(of([]));

      expect(component['isDeletingServer']()).toBe(false);

      component['confirmDeleteServer']();

      expect(component['isDeletingServer']()).toBe(false);
    });
  });

  describe('Office Delete', () => {
    const mockOffices: OfficeViewModel[] = [
      { id: 1, name: 'Office 1' },
      { id: 2, name: 'Office 2' },
    ];

    const mockOfficeDetail: OfficeDetailViewModel = {
      id: 1,
      name: 'Office 1',
      servers: [],
    };

    const mockOfficeDetailWithServers: OfficeDetailViewModel = {
      id: 1,
      name: 'Office 1',
      servers: [mockServers[0], mockServers[1]],
    };

    it('should open delete modal and fetch office details when openDeleteOfficeModal is called', () => {
      const office = mockOffices[0];
      officeService.getById.mockReturnValue(of(mockOfficeDetail));

      component['openDeleteOfficeModal'](office);

      expect(component['isDeleteOfficeModalVisible']()).toBe(true);
      expect(component['officeToDelete']()).toEqual(office);
      expect(officeService.getById).toHaveBeenCalledWith(office.id);
    });

    it('should close delete modal and clear all office delete state when closeDeleteOfficeModal is called', () => {
      const office = mockOffices[0];
      component['officeToDelete'].set(office);
      component['officeDetailToDelete'].set(mockOfficeDetail);
      component['isDeleteOfficeModalVisible'].set(true);

      component['closeDeleteOfficeModal']();

      expect(component['isDeleteOfficeModalVisible']()).toBe(false);
      expect(component['officeToDelete']()).toBeNull();
      expect(component['officeDetailToDelete']()).toBeNull();
    });

    it('should delete office when office has no associated servers', () => {
      component['officeDetailToDelete'].set(mockOfficeDetail);
      officeService.delete.mockReturnValue(of(void 0));
      officeService.getAll.mockReturnValue(of([mockOffices[1]]));

      component['confirmDeleteOffice']();

      expect(officeService.delete).toHaveBeenCalledWith(mockOfficeDetail.id);
    });

    it('should not delete office when office has associated servers', () => {
      component['officeDetailToDelete'].set(mockOfficeDetailWithServers);

      component['confirmDeleteOffice']();

      expect(officeService.delete).not.toHaveBeenCalled();
    });

    it('should not delete if officeDetailToDelete is null', () => {
      component['officeDetailToDelete'].set(null);

      component['confirmDeleteOffice']();

      expect(officeService.delete).not.toHaveBeenCalled();
    });

    it('should return true from hasAssociatedServers when office has servers', () => {
      component['officeDetailToDelete'].set(mockOfficeDetailWithServers);

      expect(component['hasAssociatedServers']()).toBe(true);
    });

    it('should return false from hasAssociatedServers when office has no servers', () => {
      component['officeDetailToDelete'].set(mockOfficeDetail);

      expect(component['hasAssociatedServers']()).toBe(false);
    });

    it('should set loading states correctly during delete process', () => {
      component['officeDetailToDelete'].set(mockOfficeDetail);
      officeService.delete.mockReturnValue(of(void 0));
      officeService.getAll.mockReturnValue(of([]));

      expect(component['isDeletingOffice']()).toBe(false);

      component['confirmDeleteOffice']();

      expect(component['isDeletingOffice']()).toBe(false);
    });
  });
});
