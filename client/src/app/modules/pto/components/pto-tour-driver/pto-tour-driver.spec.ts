import { ComponentFixture, TestBed } from '@angular/core/testing';

import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { provideZonelessChangeDetection } from '@angular/core';
import { PTOTourDriver } from 'app/modules/pto/components/pto-tour-driver/pto-tour-driver';

describe('PTOTourDriver', () => {
  let component: PTOTourDriver;
  let fixture: ComponentFixture<PTOTourDriver>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [PTOTourDriver],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideZonelessChangeDetection(),
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(PTOTourDriver);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
