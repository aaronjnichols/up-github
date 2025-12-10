import { ComponentFixture, TestBed } from '@angular/core/testing';

import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { provideZonelessChangeDetection } from '@angular/core';
import { RequestOutlookRenderer } from 'app/modules/pto/components/request-outlook-renderer/request-outlook-renderer';

describe('RequestOutlookRenderer', () => {
  let component: RequestOutlookRenderer;
  let fixture: ComponentFixture<RequestOutlookRenderer>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [RequestOutlookRenderer],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideZonelessChangeDetection(),
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(RequestOutlookRenderer);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
