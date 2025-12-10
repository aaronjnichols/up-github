import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { TourDriver } from 'app/components/tour-driver/tour-driver';

describe('TourDriver', () => {
  let component: TourDriver;
  let fixture: ComponentFixture<TourDriver>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [TourDriver],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideZonelessChangeDetection(),
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(TourDriver);
    fixture.componentRef.setInput('config', {});
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
