import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideZonelessChangeDetection } from '@angular/core';

import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { RequestActionsRenderer } from './request-actions-renderer';

describe('RequestActionsRenderer', () => {
  let component: RequestActionsRenderer;
  let fixture: ComponentFixture<RequestActionsRenderer>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [RequestActionsRenderer],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideZonelessChangeDetection(),
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(RequestActionsRenderer);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
