import { provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';

import { TextArea } from 'app/components/textarea/textarea';

describe('TextArea', () => {
  let component: TextArea;
  let fixture: ComponentFixture<TextArea>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [TextArea],
      providers: [provideZonelessChangeDetection()],
    }).compileComponents();

    fixture = TestBed.createComponent(TextArea);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('should keep the generated textarea id stable across change detection', () => {
    const initialId = fixture.nativeElement.querySelector('textarea')?.id;

    fixture.detectChanges();

    const currentId = fixture.nativeElement.querySelector('textarea')?.id;

    expect(initialId).toBeTruthy();
    expect(currentId).toBe(initialId);
  });
});
