import { provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';

import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { NewEditRequestForm } from 'app/modules/pto/forms/new-edit-request-form/new-edit-request-form';

describe('NewEditRequestForm', () => {
  let component: NewEditRequestForm;
  let fixture: ComponentFixture<NewEditRequestForm>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [NewEditRequestForm],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideZonelessChangeDetection(),
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(NewEditRequestForm);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
