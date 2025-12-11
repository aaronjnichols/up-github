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
    fixture.componentRef.setInput('description', 'test description');
    fixture.componentRef.setInput('showText', true);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
