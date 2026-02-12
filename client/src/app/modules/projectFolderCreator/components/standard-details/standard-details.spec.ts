import { ComponentFixture, TestBed } from '@angular/core/testing';
import { StandardDetailsComponent } from 'app/modules/projectFolderCreator/components/standard-details/standard-details';
import { ServerService } from 'app/modules/projectFolderCreator/services/server.service';
import { StandardService } from 'app/modules/projectFolderCreator/services/standard.service';
import { ServerViewModel } from 'app/modules/projectFolderCreator/viewmodels/server.view-model';
import { StandardDetailViewModel } from 'app/modules/projectFolderCreator/viewmodels/standard.view-model';
import { of, throwError } from 'rxjs';
import type { MockedObject } from 'vitest';

function makeStandard(): StandardDetailViewModel {
  return {
    id: 1,
    name: 'Std',
    folders: [
      { id: 10, name: 'A', parentFolderId: null },
      { id: 11, name: 'A1', parentFolderId: 10 },
    ],
    files: [{ id: 100, name: 'file.txt', folderId: 11 }],
    servers: [
      {
        id: 1,
        name: 'Server1',
        baseDirectory: '/path',
        officeId: 1,
        office: { id: 1, name: 'Office1' },
      },
    ],
  } as StandardDetailViewModel;
}

describe('StandardDetailsComponent', () => {
  let fixture: ComponentFixture<StandardDetailsComponent>;
  let mockServerService: Partial<MockedObject<ServerService>>;
  let mockStandardService: Partial<MockedObject<StandardService>>;

  beforeEach(async () => {
    mockServerService = {
      getAll: vi.fn(),
      addStandard: vi.fn(),
      removeStandard: vi.fn(),
    } as Partial<MockedObject<ServerService>>;
    mockStandardService = {
      delete: vi.fn(),
    } as Partial<MockedObject<StandardService>>;

    await TestBed.configureTestingModule({
      imports: [StandardDetailsComponent],
      providers: [
        { provide: ServerService, useValue: mockServerService },
        { provide: StandardService, useValue: mockStandardService },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(StandardDetailsComponent);
  });

  it('renders name, tree, and servers', () => {
    fixture.componentRef.setInput('servers', []);
    fixture.componentRef.setInput('selectedStandard', makeStandard());
    fixture.componentRef.setInput('visible', true);
    fixture.detectChanges();

    const nameEl = fixture.nativeElement.querySelector('h3');
    expect(nameEl?.textContent).toContain('Std');

    const tree = fixture.nativeElement.querySelector('app-tree');
    expect(tree).toBeTruthy();
  });

  it('displays manage servers button', () => {
    fixture.componentRef.setInput('servers', []);
    fixture.componentRef.setInput('selectedStandard', makeStandard());
    fixture.componentRef.setInput('visible', true);
    fixture.detectChanges();

    const manageBtn = Array.from<Element>(
      fixture.nativeElement.querySelectorAll('app-button'),
    ).find((btn) => btn.textContent?.includes('Manage Servers'));
    expect(manageBtn).toBeTruthy();
  });

  it('opens server management modal when manage servers is clicked', () => {
    const mockServers: ServerViewModel[] = [
      {
        id: 1,
        name: 'Server1',
        baseDirectory: '/path',
        officeId: 1,
        isParentFolderRequired: false,
        office: { id: 1, name: 'Office1' },
      },
      {
        id: 2,
        name: 'Server2',
        baseDirectory: '/path2',
        officeId: 1,
        isParentFolderRequired: false,
        office: { id: 1, name: 'Office1' },
      },
    ];

    fixture.componentRef.setInput('servers', mockServers);
    fixture.componentRef.setInput('selectedStandard', makeStandard());
    fixture.componentRef.setInput('visible', true);
    fixture.detectChanges();

    fixture.componentInstance['manageServers']();

    expect(fixture.componentInstance['showServerManagement']()).toBe(true);
  });

  it('initializes checkbox states correctly based on associated servers', () => {
    const standard = makeStandard();
    standard.servers = [
      {
        id: 1,
        name: 'Server1',
        baseDirectory: '/path',
        officeId: 1,
        isParentFolderRequired: false,
        office: { id: 1, name: 'Office1' },
      },
    ];
    const mockServers: ServerViewModel[] = [
      {
        id: 1,
        name: 'Server1',
        baseDirectory: '/path',
        officeId: 1,
        isParentFolderRequired: false,
        office: { id: 1, name: 'Office1' },
      },
      {
        id: 2,
        name: 'Server2',
        baseDirectory: '/path2',
        officeId: 1,
        isParentFolderRequired: false,
        office: { id: 1, name: 'Office1' },
      },
    ];

    fixture.componentRef.setInput('servers', mockServers);
    fixture.componentRef.setInput('selectedStandard', standard);
    fixture.componentRef.setInput('visible', true);
    fixture.detectChanges();

    fixture.componentInstance['manageServers']();

    const checkStates = fixture.componentInstance['serverCheckStates']();
    expect(checkStates[1]).toBe(true);
    expect(checkStates[2]).toBe(false);
  });

  it('adds server to standard when checkbox is checked', () => {
    mockServerService.addStandard!.mockReturnValue(of(undefined));
    const standard = makeStandard();
    fixture.componentRef.setInput('servers', []);
    fixture.componentRef.setInput('selectedStandard', standard);
    fixture.componentRef.setInput('visible', true);
    fixture.detectChanges();

    fixture.componentInstance['toggleServerAssociation'](2);

    expect(mockServerService.addStandard).toHaveBeenCalledWith(2, { standardId: 1 });
  });

  it('removes server from standard when checkbox is unchecked', () => {
    mockServerService.removeStandard!.mockReturnValue(of(undefined));
    const standard = makeStandard();
    fixture.componentRef.setInput('servers', []);
    fixture.componentRef.setInput('selectedStandard', standard);
    fixture.componentRef.setInput('visible', true);
    fixture.detectChanges();

    fixture.componentInstance['serverCheckStates'].set({ 1: true });
    fixture.componentInstance['toggleServerAssociation'](1);

    expect(mockServerService.removeStandard).toHaveBeenCalledWith(1, 1);
  });

  it('handles error when adding server fails', () => {
    const errorResponse = { error: { message: 'Failed to add' } };
    mockServerService.addStandard!.mockReturnValue(throwError(() => errorResponse));
    const standard = makeStandard();
    fixture.componentRef.setInput('servers', []);
    fixture.componentRef.setInput('selectedStandard', standard);
    fixture.componentRef.setInput('visible', true);
    fixture.detectChanges();

    fixture.componentInstance['toggleServerAssociation'](2);

    expect(fixture.componentInstance['serverManagementError']()).toBe('Failed to add');
  });

  it('handles error when removing server fails', () => {
    const errorResponse = { error: { message: 'Failed to remove' } };
    mockServerService.removeStandard!.mockReturnValue(throwError(() => errorResponse));
    const standard = makeStandard();
    fixture.componentRef.setInput('servers', []);
    fixture.componentRef.setInput('selectedStandard', standard);
    fixture.componentRef.setInput('visible', true);
    fixture.detectChanges();

    fixture.componentInstance['serverCheckStates'].set({ 1: true });
    fixture.componentInstance['toggleServerAssociation'](1);

    expect(fixture.componentInstance['serverManagementError']()).toBe('Failed to remove');
  });

  it('emits updated event when server is added successfully', () => {
    mockServerService.addStandard!.mockReturnValue(of(undefined));
    const standard = makeStandard();
    fixture.componentRef.setInput('servers', []);
    fixture.componentRef.setInput('selectedStandard', standard);
    fixture.componentRef.setInput('visible', true);
    fixture.detectChanges();

    vi.spyOn(fixture.componentInstance['serversUpdated'], 'emit');
    fixture.componentInstance['toggleServerAssociation'](2);

    expect(fixture.componentInstance['serversUpdated'].emit).toHaveBeenCalled();
  });

  it('emits updated event when server is removed successfully', () => {
    mockServerService.removeStandard!.mockReturnValue(of(undefined));
    const standard = makeStandard();
    fixture.componentRef.setInput('servers', []);
    fixture.componentRef.setInput('selectedStandard', standard);
    fixture.componentRef.setInput('visible', true);
    fixture.detectChanges();

    fixture.componentInstance['serverCheckStates'].set({ 1: true });
    vi.spyOn(fixture.componentInstance['serversUpdated'], 'emit');
    fixture.componentInstance['toggleServerAssociation'](1);

    expect(fixture.componentInstance['serversUpdated'].emit).toHaveBeenCalled();
  });
});
