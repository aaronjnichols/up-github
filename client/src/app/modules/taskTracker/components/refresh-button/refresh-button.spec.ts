import { ComponentFixture, TestBed } from '@angular/core/testing';

import { RefreshButton } from './refresh-button';

describe('RefreshButton', () => {
  let component: RefreshButton;
  let fixture: ComponentFixture<RefreshButton>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [RefreshButton],
    }).compileComponents();

    fixture = TestBed.createComponent(RefreshButton);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('should emit refresh event when clicked', () => {
    const refreshSpy = vi.spyOn(component.refresh, 'emit');
    const button = fixture.nativeElement.querySelector('button');
    button.click();
    expect(refreshSpy).toHaveBeenCalled();
  });

  it('should be disabled when loading is true', () => {
    fixture.componentRef.setInput('loading', true);
    fixture.detectChanges();
    const button = fixture.nativeElement.querySelector('button');
    expect(button.disabled).toBe(true);
  });

  it('should have animate-spin class on icon when loading is true', () => {
    fixture.componentRef.setInput('loading', true);
    fixture.detectChanges();
    const icon = fixture.nativeElement.querySelector('app-icon');
    expect(icon.classList.contains('animate-spin')).toBe(true);
  });

  it('should display label when provided', () => {
    fixture.componentRef.setInput('label', 'Refresh');
    fixture.detectChanges();
    const span = fixture.nativeElement.querySelector('span');
    expect(span.textContent.trim().toLowerCase()).toBe('refresh');
  });

  it('should use task-list style when label is provided', () => {
    fixture.componentRef.setInput('label', 'Tasks');
    fixture.detectChanges();
    const button = fixture.nativeElement.querySelector('button');
    expect(button.className).toContain('rounded-xl');
    expect(button.className).toContain('text-[10px]');
  });

  it('should use sidebar collapsed style when sidebar and collapsed are true', () => {
    fixture.componentRef.setInput('sidebar', true);
    fixture.componentRef.setInput('collapsed', true);
    fixture.detectChanges();
    const button = fixture.nativeElement.querySelector('button');
    expect(button.className).toContain('w-full');
    expect(button.className).toContain('rounded-lg');
  });

  it('should use default circle style', () => {
    const button = fixture.nativeElement.querySelector('button');
    expect(button.className).toContain('btn-circle');
  });

  it('should use provided tooltip', () => {
    fixture.componentRef.setInput('tooltip', 'Custom Tooltip');
    fixture.detectChanges();
    const button = fixture.nativeElement.querySelector('button');
    expect(button.title).toBe('Custom Tooltip');
  });

  it('should generate tooltip from label if tooltip is not provided', () => {
    fixture.componentRef.setInput('label', 'Tags');
    fixture.detectChanges();
    const button = fixture.nativeElement.querySelector('button');
    expect(button.title).toBe('Refresh Tags');
  });
});
