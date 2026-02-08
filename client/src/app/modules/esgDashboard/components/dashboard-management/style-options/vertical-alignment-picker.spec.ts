import { Component, input, provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Icon } from 'app/components/icon/icon';
import { VerticalAlignmentPickerComponent } from './vertical-alignment-picker';

@Component({
  selector: 'app-icon',
  template: '',
  standalone: true,
})
class MockIconComponent {
  iconCode = input.required<string>();
}

describe('VerticalAlignmentPickerComponent', () => {
  let component: VerticalAlignmentPickerComponent;
  let fixture: ComponentFixture<VerticalAlignmentPickerComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [VerticalAlignmentPickerComponent],
      providers: [provideZonelessChangeDetection()],
    })
      .overrideComponent(VerticalAlignmentPickerComponent, {
        remove: { imports: [Icon] },
        add: { imports: [MockIconComponent] },
      })
      .compileComponents();

    fixture = TestBed.createComponent(VerticalAlignmentPickerComponent);
    fixture.componentRef.setInput('value', 'vertical-center');
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('should highlight the active value', async () => {
    fixture.componentRef.setInput('value', 'vertical-bottom');
    await fixture.whenStable();
    fixture.detectChanges();
    const activeBtn = fixture.nativeElement.querySelector('.btn-active');
    expect(activeBtn).toBeTruthy();
    expect(activeBtn.title).toBe('Bottom');
  });

  it('should emit valueChange when an option is clicked', () => {
    const spy = vi.spyOn(component.valueChange, 'emit');
    const buttons = fixture.nativeElement.querySelectorAll('button');
    buttons[0].click();
    expect(spy).toHaveBeenCalledWith('vertical-top');
  });
});
