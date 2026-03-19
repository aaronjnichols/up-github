import { ComponentFixture, TestBed } from '@angular/core/testing';
import { beforeEach, describe, expect, it } from 'vitest';
import { LegacyPill } from './legacy-pill';

describe('LegacyPill', () => {
  let component: LegacyPill;
  let fixture: ComponentFixture<LegacyPill>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [LegacyPill],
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
    throw new Error('not implemented');
  });
});
