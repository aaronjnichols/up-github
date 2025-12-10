import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { PTOTables } from 'app/modules/pto/components/pto-tables/pto-tables';

describe('PTOTables', () => {
  let component: PTOTables;
  let fixture: ComponentFixture<PTOTables>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [PTOTables],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideZonelessChangeDetection(),
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(PTOTables);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
