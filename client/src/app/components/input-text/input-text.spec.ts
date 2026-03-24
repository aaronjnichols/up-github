import { provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';

import { InputText } from 'app/components/input-text/input-text';

describe('InputText', () => {
  let component: InputText;
  let fixture: ComponentFixture<InputText>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [InputText],
      providers: [provideZonelessChangeDetection()],
    }).compileComponents();

    fixture = TestBed.createComponent(InputText);
    fixture.componentRef.setInput('name', 'testCheckbox');
    fixture.componentRef.setInput('id', 'testCheckbox');
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('should disable the input when disabled is true', () => {
    fixture.componentRef.setInput('disabled', true);
    fixture.detectChanges();

    const input: HTMLInputElement = fixture.nativeElement.querySelector('input');

    expect(input.disabled).toBe(true);
  });

  it('should keep the generated input id stable across change detection', () => {
    fixture.componentRef.setInput('id', undefined);
    fixture.detectChanges();

    const initialId = fixture.nativeElement.querySelector('input')?.id;

    fixture.detectChanges();

    const currentId = fixture.nativeElement.querySelector('input')?.id;

    expect(initialId).toBeTruthy();
    expect(currentId).toBe(initialId);
  });
});
