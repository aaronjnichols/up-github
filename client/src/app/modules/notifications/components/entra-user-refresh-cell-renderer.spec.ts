import { ComponentFixture, TestBed } from '@angular/core/testing';
import { EntraUserViewModel } from 'app/services/notifications/notification.viewmodel';
import {
  EntraUserRefreshCellRenderer,
  EntraUserRefreshCellRendererParams,
} from './entra-user-refresh-cell-renderer';

describe('EntraUserRefreshCellRenderer', () => {
  let component: EntraUserRefreshCellRenderer;
  let fixture: ComponentFixture<EntraUserRefreshCellRenderer>;

  const user: EntraUserViewModel = {
    id: 1,
    entraId: 'entra-id',
    email: 'user@atwell.com',
    displayName: 'Test User',
    userPrincipalName: 'test.user@atwell.com',
    jobTitle: 'Developer',
    department: 'IT',
    officeLocation: 'HQ',
    lastSyncedUtc: 1734261600000,
    createdUtc: 1734261600000,
    modifiedUtc: 1734261600000,
  };

  const createParams = (
    params?: Partial<EntraUserRefreshCellRendererParams>,
  ): EntraUserRefreshCellRendererParams =>
    ({
      data: user,
      isRefreshing: () => false,
      onRefresh: vi.fn(),
      ...params,
    }) as EntraUserRefreshCellRendererParams;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [EntraUserRefreshCellRenderer],
    }).compileComponents();

    fixture = TestBed.createComponent(EntraUserRefreshCellRenderer);
    component = fixture.componentInstance;
  });

  it('should create', () => {
    fixture.detectChanges();
    expect(component).toBeTruthy();
  });

  it('should show spinner when user is refreshing', () => {
    component.agInit(createParams({ isRefreshing: () => true }));
    fixture.detectChanges();

    const spinner = fixture.nativeElement.querySelector('.loading-spinner');
    const icon = fixture.nativeElement.querySelector('app-icon');

    expect(spinner).toBeTruthy();
    expect(icon).toBeFalsy();
  });

  it('should show icon when user is not refreshing', () => {
    component.agInit(createParams({ isRefreshing: () => false }));
    fixture.detectChanges();

    const spinner = fixture.nativeElement.querySelector('.loading-spinner');
    const icon = fixture.nativeElement.querySelector('app-icon');

    expect(spinner).toBeFalsy();
    expect(icon).toBeTruthy();
  });

  it('should call onRefresh callback with user when clicked', () => {
    const onRefresh = vi.fn();
    component.agInit(createParams({ onRefresh }));
    fixture.detectChanges();

    const button = fixture.nativeElement.querySelector('button');
    button.click();

    expect(onRefresh).toHaveBeenCalledWith(user);
  });

  it('should not call onRefresh callback when user is missing', () => {
    const onRefresh = vi.fn();
    component.agInit(createParams({ data: undefined, onRefresh }));
    fixture.detectChanges();

    const button = fixture.nativeElement.querySelector('button');
    button.click();

    expect(onRefresh).not.toHaveBeenCalled();
  });

  it('should update state on refresh', () => {
    component.agInit(createParams({ isRefreshing: () => false }));
    fixture.detectChanges();
    expect(fixture.nativeElement.querySelector('.loading-spinner')).toBeFalsy();

    component.refresh(createParams({ isRefreshing: () => true }));
    fixture.detectChanges();
    expect(fixture.nativeElement.querySelector('.loading-spinner')).toBeTruthy();
  });
});
