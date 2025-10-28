import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideZonelessChangeDetection } from '@angular/core';

import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { RequestDownloadRenderer } from './request-download-renderer';

describe('RequestDownloadRenderer', () => {
  let component: RequestDownloadRenderer;
  let fixture: ComponentFixture<RequestDownloadRenderer>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [RequestDownloadRenderer],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideZonelessChangeDetection(),
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(RequestDownloadRenderer);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
