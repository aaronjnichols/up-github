import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ServerFormComponent } from 'app/modules/projectFolderCreator/components/server-form/server-form';
import { OfficeService } from 'app/modules/projectFolderCreator/services/office.service';
import { ServerService } from 'app/modules/projectFolderCreator/services/server.service';
import { StandardService } from 'app/modules/projectFolderCreator/services/standard.service';
import { OfficeViewModel } from 'app/modules/projectFolderCreator/viewmodels/office.view-model';
import {
  ServerDetailViewModel,
  ServerViewModel,
} from 'app/modules/projectFolderCreator/viewmodels/server.view-model';
import { StandardDetailViewModel } from 'app/modules/projectFolderCreator/viewmodels/standard.view-model';
import { of } from 'rxjs';
import type { MockedObject } from 'vitest';

describe('ServerFormComponent', () => {
  let component: ServerFormComponent;
  let fixture: ComponentFixture<ServerFormComponent>;
  let serverService: MockedObject<ServerService>;
  let officeService: MockedObject<OfficeService>;
  let standardService: MockedObject<StandardService>;

  const mockOffices: OfficeViewModel[] = [
    { id: 1, name: 'Office 1' },
    { id: 2, name: 'Office 2' },
  ];

  const mockStandards: StandardDetailViewModel[] = [
    { id: 1, name: 'Standard 1', folders: [], files: [], servers: [] },
    { id: 2, name: 'Standard 2', folders: [], files: [], servers: [] },
  ];

  const mockServerDetail: ServerDetailViewModel = {
    id: 1,
    name: 'Test Server',
    alias: 'TS',
    baseDirectory: '/test/path',
    officeId: 1,
    isParentFolderRequired: false,
    officeName: 'Office 1',
    standards: [{ id: 1, name: 'Standard 1' }],
  };

  beforeEach(async () => {
    const serverServiceSpy = {
      create: vi.fn(),
      update: vi.fn(),
      getById: vi.fn(),
      addStandard: vi.fn(),
      removeStandard: vi.fn(),
    };
    const officeServiceSpy = {
      getAll: vi.fn(),
    };
    const standardServiceSpy = {
      getAll: vi.fn(),
    };

    await TestBed.configureTestingModule({
      imports: [ServerFormComponent],
      providers: [
        { provide: ServerService, useValue: serverServiceSpy },
        { provide: OfficeService, useValue: officeServiceSpy },
        { provide: StandardService, useValue: standardServiceSpy },
      ],
    }).compileComponents();

    serverService = TestBed.inject(ServerService) as MockedObject<ServerService>;
    officeService = TestBed.inject(OfficeService) as MockedObject<OfficeService>;
    standardService = TestBed.inject(StandardService) as MockedObject<StandardService>;

    officeService.getAll.mockReturnValue(of(mockOffices));
    standardService.getAll.mockReturnValue(of(mockStandards));

    fixture = TestBed.createComponent(ServerFormComponent);
    component = fixture.componentInstance;
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  describe('initialization', () => {
    it('should load offices on init', () => {
      fixture.detectChanges();
      expect(officeService.getAll).toHaveBeenCalled();
    });

    it('should load standards on init', () => {
      fixture.detectChanges();
      expect(standardService.getAll).toHaveBeenCalled();
    });

    it('should set submitText to Create when no server input', () => {
      fixture.detectChanges();
      expect(component['submitText']()).toBe('Create');
    });
  });

  describe('form validation', () => {
    beforeEach(() => {
      fixture.detectChanges();
    });

    it('should have invalid form initially', () => {
      expect(component['form'].invalid).toBe(true);
    });

    it('should require name', () => {
      component['form'].controls.name.setValue('');
      expect(component['form'].controls.name.invalid).toBe(true);
    });

    it('should require base directory', () => {
      component['form'].controls.baseDirectory.setValue('');
      expect(component['form'].controls.baseDirectory.invalid).toBe(true);
    });

    it('should be valid with required fields', () => {
      component['form'].controls.name.setValue('Test Server');
      component['form'].controls.baseDirectory.setValue('/test/path');
      component['form'].controls.officeId.setValue(1);
      expect(component['form'].valid).toBe(true);
    });
  });

  describe('onStandardToggle', () => {
    beforeEach(() => {
      fixture.detectChanges();
    });

    it('should add standard id when checked', () => {
      component['onStandardToggle'](1, true);
      expect(component['form'].value.standardIds).toContain(1);
    });

    it('should remove standard id when unchecked', () => {
      component['form'].patchValue({ standardIds: [1, 2] });
      component['onStandardToggle'](1, false);
      expect(component['form'].value.standardIds).not.toContain(1);
      expect(component['form'].value.standardIds).toContain(2);
    });

    it('should not add duplicate standard ids', () => {
      component['form'].patchValue({ standardIds: [1] });
      component['onStandardToggle'](1, true);
      expect(component['form'].value.standardIds?.filter((id) => id === 1).length).toBe(1);
    });
  });

  describe('onOfficeCreated', () => {
    beforeEach(() => {
      fixture.detectChanges();
    });

    it('should add new office to offices list', () => {
      const newOffice: OfficeViewModel = { id: 3, name: 'New Office' };
      component['onOfficeCreated'](newOffice);
      expect(component['offices']().some((o) => o.id === 3)).toBe(true);
    });

    it('should set new office as selected', () => {
      const newOffice: OfficeViewModel = { id: 3, name: 'New Office' };
      component['onOfficeCreated'](newOffice);
      expect(component['form'].value.officeId).toBe(3);
    });

    it('should close office form modal', () => {
      component['showOfficeForm'].set(true);
      const newOffice: OfficeViewModel = { id: 3, name: 'New Office' };
      component['onOfficeCreated'](newOffice);
      expect(component['showOfficeForm']()).toBe(false);
    });

    it('should sort offices alphabetically after adding', () => {
      const newOffice: OfficeViewModel = { id: 3, name: 'AAA Office' };
      component['onOfficeCreated'](newOffice);
      const offices = component['offices']();
      expect(offices[0].name).toBe('AAA Office');
    });
  });

  describe('submit - create mode', () => {
    beforeEach(() => {
      fixture.detectChanges();
      component['form'].controls.name.setValue('New Server');
      component['form'].controls.baseDirectory.setValue('/new/path');
      component['form'].controls.officeId.setValue(1);
    });

    it('should not submit if form is invalid', () => {
      component['form'].controls.name.setValue('');
      component['submit']();
      expect(serverService.create).not.toHaveBeenCalled();
    });

    it('should not submit if already submitting', () => {
      component['isSubmitting'].set(true);
      component['submit']();
      expect(serverService.create).not.toHaveBeenCalled();
    });

    it('should call serverService.create with correct payload', () => {
      const createdServer: ServerViewModel = {
        id: 1,
        name: 'New Server',
        alias: '',
        baseDirectory: '/new/path',
        officeId: 1,
        isParentFolderRequired: false,
        office: { id: 1, name: 'Office 1' },
      };
      serverService.create.mockReturnValue(of(createdServer));
      serverService.getById.mockReturnValue(of(mockServerDetail));

      component['submit']();

      expect(serverService.create).toHaveBeenCalledWith({
        name: 'New Server',
        alias: '',
        baseDirectory: '/new/path',
        officeId: 1,
        isParentFolderRequired: false,
        scriptPath: '',
      });
    });
  });
});
