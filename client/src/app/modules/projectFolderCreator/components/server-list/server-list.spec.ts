import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ServerListComponent } from 'app/modules/projectFolderCreator/components/server-list/server-list';
import { ServerViewModel } from 'app/modules/projectFolderCreator/viewmodels/server.view-model';

describe('ServerListComponent', () => {
  let component: ServerListComponent;
  let fixture: ComponentFixture<ServerListComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [ServerListComponent],
    }).compileComponents();

    fixture = TestBed.createComponent(ServerListComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('should emit add event when add button is clicked', () => {
    const addSpy = vi.fn();
    component.add.subscribe(addSpy);

    const addButton = fixture.nativeElement.querySelector('app-button');
    addButton.click();

    expect(addSpy).toHaveBeenCalled();
  });

  it('should emit edit event with server when edit button is clicked', () => {
    const mockServer: ServerViewModel = {
      id: 1,
      name: 'Test Server',
      alias: 'test',
      baseDirectory: 'C:\\test',
      officeId: 1,
      isParentFolderRequired: false,
      office: { id: 1, name: 'Test Office' },
    };

    fixture.componentRef.setInput('servers', [mockServer]);
    fixture.detectChanges();

    const editSpy = vi.fn();
    component.edit.subscribe(editSpy);

    const editButton = fixture.nativeElement.querySelector('app-button[text="Edit"]');
    editButton?.click();

    expect(editSpy).toHaveBeenCalledWith(mockServer);
  });

  it('should emit delete event with server when delete button is clicked', () => {
    const mockServer: ServerViewModel = {
      id: 1,
      name: 'Test Server',
      alias: 'test',
      baseDirectory: 'C:\\test',
      officeId: 1,
      isParentFolderRequired: false,
      office: { id: 1, name: 'Test Office' },
    };

    fixture.componentRef.setInput('servers', [mockServer]);
    fixture.detectChanges();

    const deleteSpy = vi.fn();
    component.delete.subscribe(deleteSpy);

    const deleteButton = fixture.nativeElement.querySelector('app-button[text="Delete"]');
    deleteButton?.click();

    expect(deleteSpy).toHaveBeenCalledWith(mockServer);
  });

  it('should display empty state when no servers are provided', () => {
    fixture.componentRef.setInput('servers', []);
    fixture.detectChanges();

    const emptyState = fixture.nativeElement.querySelector('.card-body p');
    expect(emptyState?.textContent).toContain('No servers found');
  });

  it('should display servers in table when servers are provided', () => {
    const mockServers: ServerViewModel[] = [
      {
        id: 1,
        name: 'Server 1',
        alias: 'srv1',
        baseDirectory: 'C:\\server1',
        officeId: 1,
        isParentFolderRequired: false,
        office: { id: 1, name: 'Office 1' },
      },
      {
        id: 2,
        name: 'Server 2',
        alias: 'srv2',
        baseDirectory: 'C:\\server2',
        officeId: 2,
        isParentFolderRequired: false,
        office: { id: 2, name: 'Office 2' },
      },
    ];

    fixture.componentRef.setInput('servers', mockServers);
    fixture.detectChanges();

    const rows = fixture.nativeElement.querySelectorAll('tbody tr');
    expect(rows.length).toBe(2);
  });
});
