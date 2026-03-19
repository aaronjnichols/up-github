import { provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { LegacyPill } from './legacy-pill';

describe('LegacyPill', () => {
  let component: LegacyPill;
  let fixture: ComponentFixture<LegacyPill>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [LegacyPill],
      providers: [provideZonelessChangeDetection()],
    }).compileComponents();

    fixture = TestBed.createComponent(LegacyPill);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('should show the label and detail', () => {
    fixture.componentRef.setInput('label', 'Ready');
    fixture.componentRef.setInput('detail', 'Now');
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('Ready');
    expect(fixture.nativeElement.textContent).toContain('Now');
  });

  it('should apply the success tone class', () => {
    fixture.componentRef.setInput('tone', 'success');
    fixture.detectChanges();

    const pill: HTMLElement = fixture.nativeElement.querySelector('.badge');
    expect(pill.classList.contains('badge-success')).toBe(true);
  });

  it('should emit dismiss when clicked', () => {
    const callback = vi.fn();
    component.dismiss.subscribe(callback);

    const button: HTMLButtonElement = fixture.nativeElement.querySelector('[data-testid="dismiss"]');
    button.click();

    expect(callback).toHaveBeenCalledTimes(1);
  });
});
