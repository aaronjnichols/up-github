import { provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { UserSearchService } from 'app/services/user-search/user-search.service';
import { of } from 'rxjs';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { UserSearch } from './user-search';

describe('UserSearch', () => {
  let component: UserSearch;
  let fixture: ComponentFixture<UserSearch>;

  beforeEach(async () => {
    vi.useFakeTimers();

    await TestBed.configureTestingModule({
      imports: [UserSearch],
      providers: [
        provideZonelessChangeDetection(),
        {
          provide: UserSearchService,
          useValue: {
            searchUsers: vi.fn(() => of([])),
          },
        },
      ],
    })
      .overrideComponent(UserSearch, {
        set: {
          template: '',
        },
      })
      .compileComponents();

    fixture = TestBed.createComponent(UserSearch);
    component = fixture.componentInstance;
  });

  afterEach(() => {
    vi.useRealTimers();
  });

  it('should exclude alias-matched users from local options', () => {
    fixture.componentRef.setInput('userOptions', [
      {
        id: 'user-1',
        email: 'anichols@atwell.com',
        displayName: 'Aaron Nichols',
      },
    ]);
    fixture.componentRef.setInput('excludeEmails', ['anichols@atwell-group.com']);
    fixture.componentRef.setInput('onlyShowOptions', true);
    fixture.detectChanges();

    component['searchControl'].setValue('aa');
    vi.advanceTimersByTime(350);

    expect(component['searchResults']()).toEqual([]);
  });
});
