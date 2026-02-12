import { provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';

import { Icon } from 'app/components/icon/icon';

describe('Icon', () => {
  let component: Icon;
  let fixture: ComponentFixture<Icon>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [Icon],
      providers: [provideZonelessChangeDetection()],
    }).compileComponents();

    fixture = TestBed.createComponent(Icon);
    fixture.componentRef.setInput('iconCode', 'groups');
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('should have fixed dimensions to prevent layout breakage', () => {
    const compiled = fixture.nativeElement as HTMLElement;
    const hostElement = compiled;
    const styles = window.getComputedStyle(hostElement);

    expect(styles.minWidth).toBe('24px');
    expect(styles.minHeight).toBe('24px');
    expect(styles.maxWidth).toBe('24px');
    expect(styles.maxHeight).toBe('24px');
  });

  it('should not shrink in flex layouts', () => {
    const compiled = fixture.nativeElement as HTMLElement;
    const styles = window.getComputedStyle(compiled);

    expect(styles.flexShrink).toBe('0');
  });

  it('should hide overflow to prevent layout disruption', () => {
    const compiled = fixture.nativeElement as HTMLElement;
    const styles = window.getComputedStyle(compiled);

    expect(styles.overflow).toBe('hidden');
  });

  it('should render custom icons with constrained SVG dimensions', () => {
    fixture.componentRef.setInput('iconCode', 'concur');
    fixture.detectChanges();

    const compiled = fixture.nativeElement as HTMLElement;
    const svg = compiled.querySelector('svg');

    expect(svg).toBeTruthy();
    expect(svg?.getAttribute('width')).toBe('24');
    expect(svg?.getAttribute('height')).toBe('24');
  });

  it('should maintain consistent size across all icon types', () => {
    const iconCodes: ('groups' | 'concur' | 'adp')[] = ['groups', 'concur', 'adp'];

    iconCodes.forEach((iconCode) => {
      fixture.componentRef.setInput('iconCode', iconCode);
      fixture.detectChanges();

      const compiled = fixture.nativeElement as HTMLElement;
      const styles = window.getComputedStyle(compiled);

      expect(styles.minWidth).toBe('24px');
      expect(styles.minHeight).toBe('24px');
    });
  });
});
