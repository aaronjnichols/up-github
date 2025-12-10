import { ComponentFixture, TestBed } from '@angular/core/testing';

import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { provideZonelessChangeDetection } from '@angular/core';
import { DetailItem } from 'app/components/detail-item/detail-item';

describe('DetailItem', () => {
  let component: DetailItem;
  let fixture: ComponentFixture<DetailItem>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [DetailItem],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideZonelessChangeDetection(),
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(DetailItem);
    fixture.componentRef.setInput('itemTitle', 'name');
    fixture.componentRef.setInput('itemValue', 'bob');
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
