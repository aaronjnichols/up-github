import { ComponentFixture, TestBed } from '@angular/core/testing';
import { OpacityPicker } from './opacity-picker';

describe('OpacityPicker', () => {
  let component: OpacityPicker;
  let fixture: ComponentFixture<OpacityPicker>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [OpacityPicker],
    }).compileComponents();

    fixture = TestBed.createComponent(OpacityPicker);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('should display default opacity as 100%', () => {
    const compiled = fixture.nativeElement;
    expect(compiled.textContent).toContain('100%');
  });

  it('should toggle dropdown when button is clicked', () => {
    const button = fixture.nativeElement.querySelector('button');
    expect(component['isOpen']()).toBe(false);
    button.click();
    fixture.detectChanges();
    expect(component['isOpen']()).toBe(true);
  });
});
