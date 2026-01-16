import { provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { TextSizePickerComponent } from './text-size-picker';

describe('TextSizePickerComponent', () => {
  let component: TextSizePickerComponent;
  let fixture: ComponentFixture<TextSizePickerComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [TextSizePickerComponent],
      providers: [provideZonelessChangeDetection()],
    }).compileComponents();

    fixture = TestBed.createComponent(TextSizePickerComponent);
    fixture.componentRef.setInput('value', 'text-base');
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('should reflect value in slider index', async () => {
    fixture.componentRef.setInput('value', 'text-xl');
    fixture.detectChanges();
    await fixture.whenStable();
    const input = fixture.nativeElement.querySelector('input[type="range"]') as HTMLInputElement;
    expect(Number(input.value)).toBe(4);
  });

  it('should emit valueChange when slider moves', () => {
    const spy = vi.spyOn(component.valueChange, 'emit');
    const input = fixture.nativeElement.querySelector('input[type="range"]') as HTMLInputElement;
    input.value = '1'; // text-sm
    input.dispatchEvent(new Event('input'));
    expect(spy).toHaveBeenCalledWith('text-sm');
  });
});
