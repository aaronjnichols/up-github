import { provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { vi } from 'vitest';

import { Modal } from 'app/components/modal/modal';

describe('Modal', () => {
  let component: Modal;
  let fixture: ComponentFixture<Modal>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [Modal],
      providers: [provideZonelessChangeDetection()],
    }).compileComponents();

    fixture = TestBed.createComponent(Modal);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('should not emit closed on initial render when hidden', () => {
    const closedSpy = vi.fn();
    component.closed.subscribe(closedSpy);

    fixture.detectChanges();

    expect(closedSpy).not.toHaveBeenCalled();
  });

  it('should emit opened and closed only on visibility transitions', () => {
    const openedSpy = vi.fn();
    const closedSpy = vi.fn();
    component.opened.subscribe(openedSpy);
    component.closed.subscribe(closedSpy);

    component.visible.set(true);
    fixture.detectChanges();
    component.visible.set(false);
    fixture.detectChanges();

    expect(openedSpy).toHaveBeenCalledTimes(1);
    expect(closedSpy).toHaveBeenCalledTimes(1);
  });

  it('should close when escape is pressed while visible', () => {
    component.visible.set(true);
    fixture.detectChanges();

    document.dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape', bubbles: true }));
    fixture.detectChanges();

    expect(component.visible()).toBe(false);
  });
});
