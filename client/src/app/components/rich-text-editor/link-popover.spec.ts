import { ComponentFixture, TestBed } from '@angular/core/testing';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { Icon } from '../icon/icon';
import { LinkPopover } from './link-popover';

describe('LinkPopover', () => {
  let component: LinkPopover;
  let fixture: ComponentFixture<LinkPopover>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [LinkPopover, Icon],
    }).compileComponents();

    fixture = TestBed.createComponent(LinkPopover);
    component = fixture.componentInstance;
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
});
