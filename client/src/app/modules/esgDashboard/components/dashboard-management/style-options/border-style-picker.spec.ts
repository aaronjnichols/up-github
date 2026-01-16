import { provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { BorderStylePickerComponent } from './border-style-picker';

describe('BorderStylePickerComponent', () => {
  let component: BorderStylePickerComponent;
  let fixture: ComponentFixture<BorderStylePickerComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [BorderStylePickerComponent],
      providers: [provideZonelessChangeDetection()],
    }).compileComponents();

    fixture = TestBed.createComponent(BorderStylePickerComponent);
    fixture.componentRef.setInput('value', 'solid');
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('should highlight selected border style', () => {
    fixture.componentRef.setInput('value', 'dashed');
    fixture.detectChanges();
    const activeBtn = fixture.nativeElement.querySelector('.btn-active');
    expect(activeBtn).toBeTruthy();
    expect(activeBtn.title).toBe('Dashed');
  });

  it('should emit valueChange when clicked', () => {
    const spy = vi.spyOn(component.valueChange, 'emit');
    const buttons = fixture.nativeElement.querySelectorAll('button');
    buttons[2].click(); // Dotted
    expect(spy).toHaveBeenCalledWith('dotted');
  });
});
