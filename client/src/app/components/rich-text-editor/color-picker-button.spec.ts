import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Editor } from '@tiptap/core';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { ColorPickerButton } from './color-picker-button';

describe('ColorPickerButton', () => {
  let component: ColorPickerButton;
  let fixture: ComponentFixture<ColorPickerButton>;
  let mockEditor: Editor;

  beforeEach(() => {
    mockEditor = {
      getAttributes: vi.fn().mockReturnValue({ color: 'var(--color-base-content)' }),
      chain: vi.fn().mockReturnThis(),
      focus: vi.fn().mockReturnThis(),
      setColor: vi.fn().mockReturnThis(),
      unsetColor: vi.fn().mockReturnThis(),
      run: vi.fn(),
    } as unknown as Editor;

    TestBed.configureTestingModule({
      imports: [ColorPickerButton],
    });

    fixture = TestBed.createComponent(ColorPickerButton);
    component = fixture.componentInstance;
    fixture.componentRef.setInput('editor', mockEditor);
    fixture.componentRef.setInput('colors', [
      { label: 'Default', value: 'var(--color-base-content)' },
      { label: 'Primary', value: 'var(--color-primary)' },
      { label: 'Atwell Red', value: 'var(--color-atwell-red)' },
    ]);
    fixture.componentRef.setInput('isDisabled', false);
    fixture.componentRef.setInput('stateToken', 0);
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('should display current color', () => {
    const currentColor = component['currentColor']();
    expect(currentColor).toBe('var(--color-base-content)');
  });

  it('should toggle dropdown when button is clicked', () => {
    const mockEvent = new Event('click');
    vi.spyOn(mockEvent, 'stopPropagation');
    expect(component['isOpen']()).toBe(false);
    component['toggleDropdown'](mockEvent);
    expect(mockEvent.stopPropagation).toHaveBeenCalled();
    expect(component['isOpen']()).toBe(true);
    component['toggleDropdown'](mockEvent);
    expect(component['isOpen']()).toBe(false);
  });

  it('should not toggle dropdown when disabled', () => {
    const mockEvent = new Event('click');
    fixture.componentRef.setInput('isDisabled', true);
    fixture.detectChanges();
    component['toggleDropdown'](mockEvent);
    expect(component['isOpen']()).toBe(false);
  });

  it('should close dropdown when clicking outside', () => {
    component['isOpen'].set(true);
    const outsideEvent = new Event('click');
    Object.defineProperty(outsideEvent, 'target', { value: document.body, writable: false });
    component['onDocumentClick'](outsideEvent);
    expect(component['isOpen']()).toBe(false);
  });

  it('should select color and call editor', () => {
    const changedSpy = vi.spyOn(component.colorChanged, 'emit');

    component['selectColor']('#ef4444');

    expect(mockEditor.chain).toHaveBeenCalled();
    expect(changedSpy).toHaveBeenCalledWith('#ef4444');
    expect(component['isOpen']()).toBe(false);
  });

  it('should clear color and call editor', () => {
    const changedSpy = vi.spyOn(component.colorChanged, 'emit');
    component['isOpen'].set(true);

    component['clearColor']();

    expect(mockEditor.chain).toHaveBeenCalled();
    expect(changedSpy).toHaveBeenCalledWith('');
    expect(component['isOpen']()).toBe(false);
  });

  it('should not update color when disabled', () => {
    fixture.componentRef.setInput('isDisabled', true);
    fixture.detectChanges();

    component['selectColor']('#ef4444');
    component['clearColor']();

    expect(mockEditor.chain).not.toHaveBeenCalled();
  });

  it('should close dropdown', () => {
    component['isOpen'].set(true);
    component['closeDropdown']();
    expect(component['isOpen']()).toBe(false);
  });
});
