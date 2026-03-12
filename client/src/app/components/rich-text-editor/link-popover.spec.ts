import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Editor } from '@tiptap/core';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { Icon } from '../icon/icon';
import { LinkPopover } from './link-popover';

describe('LinkPopover', () => {
  let component: LinkPopover;
  let fixture: ComponentFixture<LinkPopover>;
  let mockEditor: Editor;

  beforeEach(async () => {
    mockEditor = {
      isActive: vi.fn(() => true),
    } as unknown as Editor;

    await TestBed.configureTestingModule({
      imports: [LinkPopover, Icon],
    }).compileComponents();

    fixture = TestBed.createComponent(LinkPopover);
    component = fixture.componentInstance;
    fixture.componentRef.setInput('editor', mockEditor);
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('should render and focus input when visible', async () => {
    fixture.componentRef.setInput('visible', true);
    fixture.componentRef.setInput('initialUrl', 'https://test.com');
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();

    const input = fixture.nativeElement.querySelector('input');
    expect(input, 'Input should be rendered in the DOM').toBeTruthy();
    expect(input.value).toBe('https://test.com');

    // Wait for the focus effect/setTimeout
    await new Promise((resolve) => setTimeout(resolve, 50));
    expect(document.activeElement).toBe(input);
  });

  it('should emit linkApplied when Enter is pressed', async () => {
    fixture.componentRef.setInput('visible', true);
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();

    const spy = vi.spyOn(component.linkApplied, 'emit');

    const input = fixture.nativeElement.querySelector('input');
    input.value = 'https://google.com';
    input.dispatchEvent(new Event('input'));
    fixture.detectChanges();

    input.dispatchEvent(new KeyboardEvent('keydown', { key: 'Enter', bubbles: true }));
    fixture.detectChanges();

    expect(spy).toHaveBeenCalledWith('https://google.com');
  });

  it('should emit closed when clicking outside', async () => {
    fixture.componentRef.setInput('visible', true);
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();

    const spy = vi.spyOn(component.closed, 'emit');
    document.body.click();
    fixture.detectChanges();

    expect(spy).toHaveBeenCalled();
  });

  it('should emit linkRemoved from the remove button and ignore clicks on the toolbar link button', async () => {
    fixture.componentRef.setInput('visible', true);
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();

    const removedSpy = vi.spyOn(component.linkRemoved, 'emit');
    const closedSpy = vi.spyOn(component.closed, 'emit');

    fixture.nativeElement.querySelector('button[title="Remove link"]').click();
    fixture.detectChanges();

    expect(removedSpy).toHaveBeenCalled();

    const toolbarLinkButton = document.createElement('button');
    toolbarLinkButton.setAttribute('aria-label', 'Link');
    document.body.appendChild(toolbarLinkButton);

    component['onDocumentClick']({
      target: toolbarLinkButton,
    } as unknown as MouseEvent);

    expect(closedSpy).not.toHaveBeenCalled();
  });

  it('should emit closed on escape when visible', () => {
    fixture.componentRef.setInput('visible', true);
    fixture.detectChanges();

    const spy = vi.spyOn(component.closed, 'emit');

    component['onEscape']();

    expect(spy).toHaveBeenCalled();
  });
});
