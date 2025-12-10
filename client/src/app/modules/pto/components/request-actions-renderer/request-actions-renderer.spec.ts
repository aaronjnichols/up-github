import { provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';

import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { RequestActionsRenderer } from 'app/modules/pto/components/request-actions-renderer/request-actions-renderer';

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
