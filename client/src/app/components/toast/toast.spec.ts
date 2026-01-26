import { ComponentFixture, TestBed } from '@angular/core/testing';
import { By } from '@angular/platform-browser';
import { Icon } from 'app/components/icon/icon';
import { ToastComponent } from './toast';

describe('ToastComponent', () => {
  let component: ToastComponent;
  let fixture: ComponentFixture<ToastComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [ToastComponent],
    }).compileComponents();

    fixture = TestBed.createComponent(ToastComponent);
    component = fixture.componentInstance;
    fixture.componentRef.setInput('type', 'success');
    fixture.componentRef.setInput('title', 'Test Title');
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('should display title', () => {
    const compiled = fixture.nativeElement as HTMLElement;
    expect(compiled.textContent).toContain('Test Title');
  });

  it('should display message when provided', () => {
    fixture.componentRef.setInput('message', 'Test Message');
    fixture.detectChanges();
    const compiled = fixture.nativeElement as HTMLElement;
    expect(compiled.textContent).toContain('Test Message');
  });

  it('should emit dismiss when close button clicked', () => {
    const dismissSpy = vi.fn();
    component.dismiss.subscribe(dismissSpy);
    const button = fixture.nativeElement.querySelector('button');
    button.click();
    expect(dismissSpy).toHaveBeenCalled();
  });

  it('should use check_circle icon for success type', () => {
    fixture.componentRef.setInput('type', 'success');
    fixture.detectChanges();
    const iconDebugElement = fixture.debugElement.query(By.directive(Icon));
    expect(iconDebugElement.componentInstance.iconCode()).toBe('check_circle');
  });

  it('should use error icon for error type', () => {
    fixture.componentRef.setInput('type', 'error');
    fixture.detectChanges();
    const iconDebugElement = fixture.debugElement.query(By.directive(Icon));
    expect(iconDebugElement.componentInstance.iconCode()).toBe('error');
  });

  it('should display action button and call onClick when clicked', () => {
    const onClickSpy = vi.fn();
    const dismissSpy = vi.fn();
    component.dismiss.subscribe(dismissSpy);
    fixture.componentRef.setInput('action', { label: 'Click Me', onClick: onClickSpy });
    fixture.detectChanges();

    const actionButton = fixture.debugElement.query(By.css('.btn-primary'));
    expect(actionButton.nativeElement.textContent.trim()).toBe('Click Me');

    actionButton.nativeElement.click();
    expect(onClickSpy).toHaveBeenCalled();
    expect(dismissSpy).toHaveBeenCalled();
  });
});
