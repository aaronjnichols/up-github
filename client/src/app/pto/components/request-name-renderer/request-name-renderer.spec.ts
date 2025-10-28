import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideZonelessChangeDetection } from '@angular/core';

import { RequestNameRenderer } from './request-name-renderer';

describe('RequestNameRenderer', () => {
  let component: RequestNameRenderer;
  let fixture: ComponentFixture<RequestNameRenderer>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [RequestNameRenderer],
      providers: [
        provideZonelessChangeDetection(),
      ],
    })
    .compileComponents();

    fixture = TestBed.createComponent(RequestNameRenderer);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
