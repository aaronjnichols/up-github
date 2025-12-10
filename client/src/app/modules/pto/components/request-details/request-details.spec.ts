import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { RequestDetails } from 'app/modules/pto/components/request-details/request-details';

describe('RequestDetails', () => {
  let component: RequestDetails;
  let fixture: ComponentFixture<RequestDetails>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [RequestDetails],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideZonelessChangeDetection(),
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(RequestDetails);
    component = fixture.componentInstance;
  });

  it('should create with a fake selectedRequestData id', () => {
    fixture.componentRef.setInput('selectedRequestData', { id: 1 });
    fixture.detectChanges();
    expect(component).toBeTruthy();
  });
});
