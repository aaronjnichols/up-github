import { ComponentFixture, TestBed } from '@angular/core/testing';

import { DrawerItem } from './drawer-item';

describe('DrawerItem', () => {
  let component: DrawerItem;
  let fixture: ComponentFixture<DrawerItem>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [DrawerItem],
    }).compileComponents();

    fixture = TestBed.createComponent(DrawerItem);
    fixture.componentRef.setInput('href', 'https://atwell.com');
    fixture.componentRef.setInput('title', 'Test');
    fixture.componentRef.setInput('icon', '<svg></svg>');
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
