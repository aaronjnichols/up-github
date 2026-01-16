import { Component, input, provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Icon } from 'app/components/icon/icon';
import { AlignmentPickerComponent } from './alignment-picker';

@Component({
  selector: 'app-icon',
  template: '',
  standalone: true,
})
class MockIconComponent {
  iconCode = input.required<string>();
}

describe('AlignmentPickerComponent', () => {
  let component: AlignmentPickerComponent;
  let fixture: ComponentFixture<AlignmentPickerComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [AlignmentPickerComponent],
      providers: [provideZonelessChangeDetection()],
    })
      .overrideComponent(AlignmentPickerComponent, {
        remove: { imports: [Icon] },
        add: { imports: [MockIconComponent] },
      })
      .compileComponents();

    fixture = TestBed.createComponent(AlignmentPickerComponent);
    fixture.componentRef.setInput('value', 'text-left');
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('should highlight the active value', async () => {
    fixture.componentRef.setInput('value', 'text-center');
    await fixture.whenStable();
    fixture.detectChanges();
    const activeBtn = fixture.nativeElement.querySelector('.btn-active');
    expect(activeBtn).toBeTruthy();
    expect(activeBtn.title).toBe('Center');
  });

  it('should emit valueChange when an option is clicked', () => {
    const spy = vi.spyOn(component.valueChange, 'emit');
    const buttons = fixture.nativeElement.querySelectorAll('button');
    buttons[2].click(); // Right
    expect(spy).toHaveBeenCalledWith('text-right');
  });
});
