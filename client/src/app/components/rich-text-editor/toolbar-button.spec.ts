import { ComponentFixture, TestBed } from '@angular/core/testing';
import { By } from '@angular/platform-browser';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { ToolbarButton } from './toolbar-button';

describe('ToolbarButton', () => {
  let component: ToolbarButton;
  let fixture: ComponentFixture<ToolbarButton>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [ToolbarButton],
    }).compileComponents();

    fixture = TestBed.createComponent(ToolbarButton);
    component = fixture.componentInstance;
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('should render button with correct title and aria-label', async () => {
    fixture.componentRef.setInput('ariaLabel', 'Bold');
    fixture.componentRef.setInput('title', 'Bold (Ctrl+B)');
    fixture.detectChanges();

    const button = fixture.debugElement.query(By.css('button'));
    expect(button.nativeElement.getAttribute('aria-label')).toBe('Bold');
    expect(button.nativeElement.getAttribute('title')).toBe('Bold (Ctrl+B)');
  });

  it('should apply btn-active class when isActive is true', async () => {
    fixture.componentRef.setInput('ariaLabel', 'Test');
    fixture.componentRef.setInput('title', 'Test');
    fixture.componentRef.setInput('isActive', true);
    fixture.detectChanges();

    const button = fixture.debugElement.query(By.css('button'));
    expect(button.nativeElement.classList.contains('btn-active')).toBe(true);
    expect(button.nativeElement.getAttribute('aria-pressed')).toBe('true');
  });

  it('should be disabled when isDisabled is true', async () => {
    fixture.componentRef.setInput('ariaLabel', 'Test');
    fixture.componentRef.setInput('title', 'Test');
    fixture.componentRef.setInput('isDisabled', true);
    fixture.detectChanges();

    const button = fixture.debugElement.query(By.css('button'));
    expect(button.nativeElement.disabled).toBe(true);
  });

  it('should emit buttonClick when clicked', async () => {
    fixture.componentRef.setInput('ariaLabel', 'Test');
    fixture.componentRef.setInput('title', 'Test');
    fixture.detectChanges();

    const spy = vi.spyOn(component.buttonClick, 'emit');
    const button = fixture.debugElement.query(By.css('button'));
    button.nativeElement.click();

    expect(spy).toHaveBeenCalled();
  });

  it('should render icon when iconCode is provided', async () => {
    fixture.componentRef.setInput('ariaLabel', 'Test');
    fixture.componentRef.setInput('title', 'Test');
    fixture.componentRef.setInput('iconCode', 'format_bold');
    fixture.detectChanges();

    const icon = fixture.debugElement.query(By.css('app-icon'));
    expect(icon).toBeTruthy();
  });
});
