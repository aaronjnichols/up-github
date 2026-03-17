import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Editor } from '@tiptap/core';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { FontSizePicker } from './font-size-picker';

describe('FontSizePicker', () => {
  let component: FontSizePicker;
  let fixture: ComponentFixture<FontSizePicker>;
  let mockEditor: Editor;

  beforeEach(async () => {
    mockEditor = {
      getAttributes: vi.fn().mockReturnValue({ fontSize: '24px' }),
      chain: vi.fn().mockReturnThis(),
      focus: vi.fn().mockReturnThis(),
      setFontSize: vi.fn().mockReturnThis(),
      unsetFontSize: vi.fn().mockReturnThis(),
      run: vi.fn(),
    } as unknown as Editor;

    await TestBed.configureTestingModule({
      imports: [FontSizePicker],
    }).compileComponents();

    fixture = TestBed.createComponent(FontSizePicker);
    component = fixture.componentInstance;
    fixture.componentRef.setInput('editor', mockEditor);
    fixture.componentRef.setInput('fontSizes', ['12px', '24px', '36px']);
    fixture.componentRef.setInput('isDisabled', false);
    fixture.componentRef.setInput('stateToken', 0);
    fixture.detectChanges();
  });

  it('creates the picker', () => {
    expect(component).toBeTruthy();
  });

  it('displays the current font size and toggles the dropdown', () => {
    expect(fixture.nativeElement.textContent).toContain('24');
    expect(component['isOpen']()).toBe(false);

    fixture.nativeElement.querySelector('button').click();
    fixture.detectChanges();

    expect(component['isOpen']()).toBe(true);
  });

  it('does not open when disabled and closes on outside clicks', () => {
    fixture.componentRef.setInput('isDisabled', true);
    fixture.detectChanges();

    fixture.nativeElement.querySelector('button').click();
    fixture.detectChanges();

    expect(component['isOpen']()).toBe(false);

    fixture.componentRef.setInput('isDisabled', false);
    fixture.detectChanges();
    component['isOpen'].set(true);
    component['onDocumentClick'](new MouseEvent('click'));

    expect(component['isOpen']()).toBe(false);
  });

  it('selects and clears font sizes through editor commands', () => {
    const changedSpy = vi.spyOn(component.fontSizeChanged, 'emit');

    component['selectFontSize']('36px');

    expect(mockEditor.chain).toHaveBeenCalled();
    expect(changedSpy).toHaveBeenCalledWith('36px');
    expect(component['isOpen']()).toBe(false);

    component['isOpen'].set(true);
    component['clearFontSize']();

    expect(changedSpy).toHaveBeenCalledWith('');
    expect(component['isOpen']()).toBe(false);
  });
});
