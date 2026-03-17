import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Editor } from '@tiptap/core';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { OpacityPicker } from './opacity-picker';

describe('OpacityPicker', () => {
  let component: OpacityPicker;
  let fixture: ComponentFixture<OpacityPicker>;
  let mockEditor: Editor;

  beforeEach(async () => {
    mockEditor = {
      getAttributes: vi.fn().mockReturnValue({ opacity: '0.5' }),
      chain: vi.fn().mockReturnThis(),
      focus: vi.fn().mockReturnThis(),
      setOpacity: vi.fn().mockReturnThis(),
      unsetOpacity: vi.fn().mockReturnThis(),
      run: vi.fn(),
    } as unknown as Editor;

    await TestBed.configureTestingModule({
      imports: [OpacityPicker],
    }).compileComponents();

    fixture = TestBed.createComponent(OpacityPicker);
    component = fixture.componentInstance;
    fixture.componentRef.setInput('editor', mockEditor);
    fixture.componentRef.setInput('opacityOptions', [
      { label: '100%', value: '1' },
      { label: '50%', value: '0.5' },
      { label: '25%', value: '0.25' },
    ]);
    fixture.componentRef.setInput('isDisabled', false);
    fixture.componentRef.setInput('stateToken', 0);
    fixture.detectChanges();
  });

  it('creates the picker', () => {
    expect(component).toBeTruthy();
  });

  it('displays the current opacity and toggles the dropdown', () => {
    expect(fixture.nativeElement.textContent).toContain('50%');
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

  it('selects and clears opacity through editor commands', () => {
    const changedSpy = vi.spyOn(component.opacityChanged, 'emit');

    component['selectOpacity']('0.25');

    expect(mockEditor.chain).toHaveBeenCalled();
    expect(changedSpy).toHaveBeenCalledWith('0.25');
    expect(component['isOpen']()).toBe(false);

    component['isOpen'].set(true);
    component['clearOpacity']();

    expect(changedSpy).toHaveBeenCalledWith('');
    expect(component['isOpen']()).toBe(false);
  });
});
