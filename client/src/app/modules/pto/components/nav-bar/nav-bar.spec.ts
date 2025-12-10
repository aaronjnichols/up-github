import { ComponentFixture, TestBed } from '@angular/core/testing';

import { provideZonelessChangeDetection } from '@angular/core';
import { provideRouter } from '@angular/router';
import { PtoNavBar } from 'app/modules/pto/components/nav-bar/nav-bar';

describe('PtoNavBar', () => {
  let component: PtoNavBar;
  let fixture: ComponentFixture<PtoNavBar>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [PtoNavBar],
      providers: [provideZonelessChangeDetection(), provideRouter([])],
    }).compileComponents();

    fixture = TestBed.createComponent(PtoNavBar);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
