import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ICellRendererParams } from 'ag-grid-enterprise';
import { EntraUserViewModel } from 'app/services/notifications/notification.viewmodel';
import { EntraUserAvatarCellRenderer } from './entra-user-avatar-cell-renderer';

describe('EntraUserAvatarCellRenderer', () => {
  let component: EntraUserAvatarCellRenderer;
  let fixture: ComponentFixture<EntraUserAvatarCellRenderer>;

  const user: EntraUserViewModel = {
    id: 6,
    entraId: 'entra-id',
    email: 'amay@atwell-group.com',
    displayName: 'Andy May',
    photoUrl: '/task-tracker/users/entra-id/photo',
    photoBlobUri: 'https://example.com/photo.jpg',
    userPrincipalName: 'amay@atwell-group.com',
    jobTitle: 'Director',
    department: 'IT',
    officeLocation: 'HQ',
    lastSyncedUtc: 1734261600000,
    createdUtc: 1734261600000,
    modifiedUtc: 1734261600000,
  };

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [EntraUserAvatarCellRenderer],
    }).compileComponents();

    fixture = TestBed.createComponent(EntraUserAvatarCellRenderer);
    component = fixture.componentInstance;
  });

  it('should create', () => {
    fixture.detectChanges();
    expect(component).toBeTruthy();
  });

  it('should render avatar with user data', () => {
    component.agInit({ data: user } as ICellRendererParams<EntraUserViewModel>);
    fixture.detectChanges();

    const avatar = fixture.nativeElement.querySelector('app-avatar');
    expect(avatar).toBeTruthy();
  });

  it('should clear avatar when data is missing', () => {
    component.agInit({ data: user } as ICellRendererParams<EntraUserViewModel>);
    fixture.detectChanges();
    expect(fixture.nativeElement.querySelector('app-avatar')).toBeTruthy();

    component.refresh({ data: undefined } as ICellRendererParams<EntraUserViewModel>);
    fixture.detectChanges();
    expect(fixture.nativeElement.querySelector('app-avatar')).toBeFalsy();
  });
});
