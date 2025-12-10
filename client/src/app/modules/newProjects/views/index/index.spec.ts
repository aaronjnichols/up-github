import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import NewProjectsIndexComponent from 'app/modules/newProjects/views/index/index';

describe('NewProjectsIndexComponent', () => {
  let component: NewProjectsIndexComponent;
  let fixture: ComponentFixture<NewProjectsIndexComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [NewProjectsIndexComponent],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideZonelessChangeDetection(),
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(NewProjectsIndexComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
