import { provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { By } from '@angular/platform-browser';
import { UserSearch } from 'app/components/user/user-search/user-search';
import { UserSearchResult } from 'app/models/user';
import { UserSearchService } from 'app/services/user-search/user-search.service';
import { of } from 'rxjs';
import { vi } from 'vitest';
import { SingleUserPicker } from './single-user-picker';

describe('SingleUserPicker', () => {
  let component: SingleUserPicker;
  let fixture: ComponentFixture<SingleUserPicker>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [SingleUserPicker],
      providers: [
        provideZonelessChangeDetection(),
        {
          provide: UserSearchService,
          useValue: {
            searchUsers: vi.fn(() => of([])),
          },
        },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(SingleUserPicker);
    component = fixture.componentInstance;
  });

  it('should render app-user-search when no user is selected', () => {
    fixture.detectChanges();

    expect(fixture.debugElement.query(By.directive(UserSearch))).not.toBeNull();
  });

  it('should render a selected-user card and hide search when a user is selected', () => {
    fixture.componentRef.setInput('value', {
      id: 'user-1',
      email: 'user@example.com',
      displayName: 'Test User',
    });
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('Test User');
    expect(fixture.debugElement.query(By.directive(UserSearch))).toBeNull();
  });

  it('should emit selected users', () => {
    const emitSpy = vi.spyOn(component.userSelected, 'emit');
    const selectedUser: UserSearchResult = {
      id: 'user-2',
      email: 'selected@example.com',
      displayName: 'Selected User',
    };
    fixture.detectChanges();

    const searchComponent = fixture.debugElement.query(By.directive(UserSearch))
      .componentInstance as UserSearch;
    searchComponent.userSelected.emit(selectedUser);

    expect(emitSpy).toHaveBeenCalledWith(selectedUser);
  });

  it('should emit clear from the close button', () => {
    const emitSpy = vi.spyOn(component.cleared, 'emit');
    fixture.componentRef.setInput('value', {
      id: 'user-1',
      email: 'user@example.com',
      displayName: 'Test User',
    });
    fixture.detectChanges();

    (fixture.nativeElement.querySelector('button') as HTMLButtonElement).click();

    expect(emitSpy).toHaveBeenCalledOnce();
  });

  it('should respect readOnly', () => {
    fixture.componentRef.setInput('readOnly', true);
    fixture.detectChanges();

    expect(fixture.debugElement.query(By.directive(UserSearch))).toBeNull();

    fixture.componentRef.setInput('value', {
      id: 'user-1',
      email: 'user@example.com',
      displayName: 'Test User',
    });
    fixture.detectChanges();

    expect(fixture.nativeElement.querySelector('button')).toBeNull();
  });

  it('should pass through search inputs', () => {
    const options: UserSearchResult[] = [
      {
        id: 'user-1',
        email: 'user@example.com',
        displayName: 'Test User',
      },
    ];
    fixture.componentRef.setInput('excludeEmails', ['skip@example.com']);
    fixture.componentRef.setInput('userOptions', options);
    fixture.componentRef.setInput('onlyShowOptions', true);
    fixture.componentRef.setInput('modulePath', 'whiteboard');
    fixture.componentRef.setInput('placeholder', 'Search requestor...');
    fixture.detectChanges();

    const searchComponent = fixture.debugElement.query(By.directive(UserSearch))
      .componentInstance as UserSearch;

    expect(searchComponent.excludeEmails()).toEqual(['skip@example.com']);
    expect(searchComponent.userOptions()).toEqual(options);
    expect(searchComponent.onlyShowOptions()).toBe(true);
    expect(searchComponent.modulePath()).toBe('whiteboard');
    expect(searchComponent.placeholder()).toBe('Search requestor...');
  });
});
