import { provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';

import { Iframe } from 'app/components/iframe/iframe';

describe('Iframe', () => {
  let component: Iframe;
  let fixture: ComponentFixture<Iframe>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [Iframe],
      providers: [provideZonelessChangeDetection()],
    }).compileComponents();

    fixture = TestBed.createComponent(Iframe);
    fixture.componentRef.setInput('src', 'https://atwell.com');
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
