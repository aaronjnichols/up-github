import { provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { vi } from 'vitest';
import { MemberPicker } from './member-picker';

describe('MemberPicker', () => {
  let component: MemberPicker;
  let fixture: ComponentFixture<MemberPicker>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [MemberPicker],
      providers: [provideZonelessChangeDetection()],
    })
      .overrideComponent(MemberPicker, {
        set: {
          template: '',
        },
      })
      .compileComponents();

    fixture = TestBed.createComponent(MemberPicker);
    component = fixture.componentInstance;
  });

  it('should not add a duplicate user when aliases normalize to the same assignee key', () => {
    const emit = vi.fn();
    component.memberAdded.subscribe(emit);

    fixture.componentRef.setInput('members', [
      {
        userId: 'user-1',
        email: 'anichols@atwell-group.com',
        displayName: 'Aaron Nichols',
      },
    ]);
    fixture.detectChanges();

    component['onUserSelected']({
      id: 'user-1',
      email: 'anichols@atwell.com',
      displayName: 'Aaron Nichols',
    });

    expect(emit).not.toHaveBeenCalled();
    expect(component['selectedMembers']()).toHaveLength(1);
  });
});
