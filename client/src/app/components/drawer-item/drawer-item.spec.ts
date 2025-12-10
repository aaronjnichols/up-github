import { provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';

import { DrawerItem } from 'app/components/drawer-item/drawer-item';

describe('DrawerItem', () => {
  let component: DrawerItem;
  let fixture: ComponentFixture<DrawerItem>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [DrawerItem],
      providers: [provideZonelessChangeDetection()],
    }).compileComponents();

    fixture = TestBed.createComponent(DrawerItem);
    fixture.componentRef.setInput('href', 'https://atwell.com');
    fixture.componentRef.setInput('text', 'Test');
    fixture.componentRef.setInput('iconCode', 'groups');
    fixture.componentRef.setInput('routeCode', 'home');
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
