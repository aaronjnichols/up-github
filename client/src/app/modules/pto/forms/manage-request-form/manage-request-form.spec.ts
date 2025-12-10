import { provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';

import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { ManageRequestForm } from 'app/modules/pto/forms/manage-request-form/manage-request-form';

describe('ManageRequestForm', () => {
  let component: ManageRequestForm;
  let fixture: ComponentFixture<ManageRequestForm>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [ManageRequestForm],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideZonelessChangeDetection(),
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(ManageRequestForm);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
